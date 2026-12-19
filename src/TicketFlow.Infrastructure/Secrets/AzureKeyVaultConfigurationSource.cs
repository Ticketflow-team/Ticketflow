namespace TicketFlow.Infrastructure.Secrets;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Primitives;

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

public sealed class AzureKeyVaultConfigurationProvider : IConfigurationProvider
{
    private readonly Uri _vaultUri;
    private readonly HttpMessageHandler? _handler;
    private readonly Dictionary<string, string?> _data = new(StringComparer.OrdinalIgnoreCase);
    private readonly StaticReloadToken _reloadToken = new();

    public AzureKeyVaultConfigurationProvider(Uri vaultUri, HttpMessageHandler? handler = null)
    {
        ArgumentNullException.ThrowIfNull(vaultUri);
        _vaultUri = vaultUri;
        _handler = handler;
    }

    public bool TryGet(string key, out string? value) => _data.TryGetValue(key, out value);

    public void Set(string key, string? value) => _data[key] = value;

    public IChangeToken GetReloadToken() => _reloadToken;

    public void Load()
    {
        using var httpClient = _handler is null
            ? new HttpClient { Timeout = TimeSpan.FromSeconds(10) }
            : new HttpClient(_handler, disposeHandler: false) { Timeout = TimeSpan.FromSeconds(10) };

        var client = new AzureKeyVaultClient(httpClient);
        var loaded = client.LoadAllSecretsAsync(_vaultUri).GetAwaiter().GetResult();

        foreach (var kvp in loaded)
        {
            _data[kvp.Key] = kvp.Value;
        }
    }

    public IEnumerable<string> GetChildKeys(IEnumerable<string> earlierKeys, string? parentPath)
    {
        var prefix = parentPath is null ? string.Empty : parentPath + ConfigurationPath.KeyDelimiter;

        var keys = _data
            .Where(kvp => kvp.Key.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
            .Select(kvp => Segment(kvp.Key, prefix.Length));

        return keys.Concat(earlierKeys).OrderBy(k => k, StringComparer.OrdinalIgnoreCase);
    }

    private static string Segment(string key, int prefixLength)
    {
        var indexOf = key.IndexOf(ConfigurationPath.KeyDelimiter, prefixLength, StringComparison.OrdinalIgnoreCase);
        return indexOf < 0 ? key[prefixLength..] : key[prefixLength..indexOf];
    }

    private sealed class StaticReloadToken : IChangeToken
    {
        public bool HasChanged => false;
        public bool ActiveChangeCallbacks => false;
        public IDisposable RegisterChangeCallback(Action<object?> callback, object? state) => NullDisposable.Instance;

        private sealed class NullDisposable : IDisposable
        {
            public static readonly NullDisposable Instance = new();
            public void Dispose() { }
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
