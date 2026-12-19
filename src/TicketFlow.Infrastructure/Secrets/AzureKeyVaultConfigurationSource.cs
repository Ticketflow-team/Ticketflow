namespace TicketFlow.Infrastructure.Secrets;

using Microsoft.Extensions.Configuration;

/// <summary>
/// Source et fournisseur de configuration IConfiguration pour Azure Key Vault (DEV-04).
/// </summary>
public sealed class AzureKeyVaultConfigurationSource : IConfigurationSource
{
    public AzureKeyVaultConfigurationSource(Uri vaultUri, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(vaultUri);
        VaultUri = vaultUri;
        Handler = handler;
    }

    public Uri VaultUri { get; }

    public HttpMessageHandler? Handler { get; }

    public IConfigurationProvider Build(IConfigurationBuilder builder) =>
        new AzureKeyVaultConfigurationProvider(VaultUri, Handler);
}

public sealed class AzureKeyVaultConfigurationProvider : ConfigurationProvider
{
    private readonly Uri _vaultUri;
    private readonly HttpMessageHandler? _handler;

    public AzureKeyVaultConfigurationProvider(Uri vaultUri, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(vaultUri);
        _vaultUri = vaultUri;
        _handler = handler;
    }

    public override void Load()
    {
        using var httpClient = _handler is null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(10) }
            : new HttpClient(_handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(10) };

        var client = new AzureKeyVaultClient(httpClient);
        var loaded = client.LoadAllSecretsAsync(_vaultUri).GetAwaiter().GetResult();

        foreach (var kvp in loaded)
        {
            Data[kvp.Key] = kvp.Value;
        }
    }
}

public static class AzureKeyVaultConfigurationExtensions
{
    /// <summary>
    /// Charge les secrets depuis Azure Key Vault via Managed Identity si KEYVAULT_URI est défini.
    /// En développement local sans KEYVAULT_URI, la configuration continue avec user-secrets / env vars.
    /// </summary>
    public static IConfigurationBuilder AddAzureKeyVaultSecrets(
        this IConfigurationBuilder builder,
        string? vaultUriString,
        HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        if (string.IsNullOrWhiteSpace(vaultUriString))
        {
            return builder;
        }

        if (!Uri.TryCreate(vaultUriString, UriKind.Absolute, out var vaultUri) ||
            !string.Equals(vaultUri.Scheme, Uri.UriSchemeHttps, StringComparison.OrdinalIgnoreCase))
        {
            throw new ArgumentException("KEYVAULT_URI must be a valid HTTPS URI.", nameof(vaultUriString));
        }

        return builder.Add(new AzureKeyVaultConfigurationSource(vaultUri, handler));
    }
}
