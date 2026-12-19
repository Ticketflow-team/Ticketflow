namespace TicketFlow.Infrastructure.Secrets;

using System.Net.Http.Headers;
using System.Text.Json;

/// <summary>
/// Client Azure Key Vault sans dépendance tierce utilisant l'identité managée
/// (Azure App Service IDENTITY_ENDPOINT ou IMDS 169.254.169.254 — zéro secret en code, T12/T20).
/// </summary>
public sealed class AzureKeyVaultClient
{
    private const string KeyVaultResource = "https://vault.azure.net";
    private const string KeyVaultApiVersion = "7.4";
    private const string ImdsEndpoint = "http://169.254.169.254/metadata/identity/oauth2/token";

    private readonly HttpClient _httpClient;
    private readonly Func<string, string?> _getEnvironmentVariable;

    public AzureKeyVaultClient(
        HttpClient httpClient,
        Func<string, string?>? getEnvironmentVariable = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        _httpClient = httpClient;
        _getEnvironmentVariable = getEnvironmentVariable ?? Environment.GetEnvironmentVariable;
    }

    public async Task<string> AcquireManagedIdentityTokenAsync(CancellationToken cancellationToken = default)
    {
        var identityEndpoint = _getEnvironmentVariable("IDENTITY_ENDPOINT");
        var identityHeader = _getEnvironmentVariable("IDENTITY_HEADER");

        HttpRequestMessage request;
        if (!string.IsNullOrWhiteSpace(identityEndpoint) && !string.IsNullOrWhiteSpace(identityHeader))
        {
            var separator = identityEndpoint.Contains('?', StringComparison.Ordinal) ? "&" : "?";
            var uri = $"{identityEndpoint}{separator}resource={Uri.EscapeDataString(KeyVaultResource)}&api-version=2019-08-01";
            request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Add("X-IDENTITY-HEADER", identityHeader);
        }
        else
        {
            var uri = $"{ImdsEndpoint}?api-version=2018-02-01&resource={Uri.EscapeDataString(KeyVaultResource)}";
            request = new HttpRequestMessage(HttpMethod.Get, uri);
            request.Headers.Add("Metadata", "true");
        }

        using (request)
        using (var response = await _httpClient.SendAsync(request, cancellationToken).ConfigureAwait(false))
        {
            response.EnsureSuccessStatusCode();
            var json = await response.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using var doc = JsonDocument.Parse(json);
            if (!doc.RootElement.TryGetProperty("access_token", out var tokenProp) ||
                string.IsNullOrWhiteSpace(tokenProp.GetString()))
            {
                throw new InvalidOperationException("Azure Managed Identity response did not contain an access_token.");
            }

            return tokenProp.GetString()!;
        }
    }

    public async Task<IReadOnlyDictionary<string, string?>> LoadAllSecretsAsync(
        Uri vaultUri,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(vaultUri);

        var token = await AcquireManagedIdentityTokenAsync(cancellationToken).ConfigureAwait(false);
        var secrets = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

        var baseUri = vaultUri.ToString().TrimEnd('/');
        var listUri = new Uri($"{baseUri}/secrets?api-version={KeyVaultApiVersion}");

        using var listRequest = new HttpRequestMessage(HttpMethod.Get, listUri);
        listRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var listResponse = await _httpClient.SendAsync(listRequest, cancellationToken).ConfigureAwait(false);
        listResponse.EnsureSuccessStatusCode();

        var listJson = await listResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
        using var listDoc = JsonDocument.Parse(listJson);

        if (!listDoc.RootElement.TryGetProperty("value", out var items) ||
            items.ValueKind != JsonValueKind.Array)
        {
            return secrets;
        }

        foreach (var item in items.EnumerateArray())
        {
            if (item.TryGetProperty("attributes", out var attrs) &&
                attrs.TryGetProperty("enabled", out var enabled) &&
                enabled.ValueKind == JsonValueKind.False)
            {
                continue;
            }

            if (!item.TryGetProperty("id", out var idProp))
            {
                continue;
            }

            var secretId = idProp.GetString();
            if (string.IsNullOrWhiteSpace(secretId))
            {
                continue;
            }

            var secretUri = new Uri($"{secretId}?api-version={KeyVaultApiVersion}");
            using var getRequest = new HttpRequestMessage(HttpMethod.Get, secretUri);
            getRequest.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

            using var getResponse = await _httpClient.SendAsync(getRequest, cancellationToken).ConfigureAwait(false);
            getResponse.EnsureSuccessStatusCode();

            var secretJson = await getResponse.Content.ReadAsStringAsync(cancellationToken).ConfigureAwait(false);
            using var secretDoc = JsonDocument.Parse(secretJson);

            var secretValue = secretDoc.RootElement.TryGetProperty("value", out var valProp)
                ? valProp.GetString()
                : null;

            var secretName = ExtractSecretName(secretId);
            if (!string.IsNullOrWhiteSpace(secretName))
            {
                // Convention Azure Key Vault : "--" est mappé vers ":" pour IConfiguration (.NET)
                var configKey = secretName.Replace("--", ":", StringComparison.Ordinal);
                secrets[configKey] = secretValue;
            }
        }

        return secrets;
    }

    private static string ExtractSecretName(string secretId)
    {
        if (!Uri.TryCreate(secretId, UriKind.Absolute, out var uri))
        {
            return string.Empty;
        }

        var segments = uri.AbsolutePath.Split('/', StringSplitOptions.RemoveEmptyEntries);
        return segments.Length >= 2 ? segments[1] : string.Empty;
    }
}
