namespace TicketFlow.Infrastructure.Identity;

using System.Security.Cryptography;
using System.Text.Json;

/// <summary>
/// Provides trusted public signing keys (RSA / ECDsa) from a Keycloak OIDC JWKS endpoint,
/// supporting safe caching and key-rotation refresh (DEV-08 / T09 / T18).
/// </summary>
public interface IJwksKeyProvider
{
    Task<IReadOnlyList<JwkSigningKey>> GetSigningKeysAsync(
        string? requiredKeyId = null,
        CancellationToken ct = default);
}

/// <summary>
/// Represents a single parsed public signing key from JWKS (<c>RS256</c> or <c>ES256</c>).
/// </summary>
public sealed class JwkSigningKey : IDisposable
{
    public JwkSigningKey(string keyId, string algorithm, RSA? rsa, ECDsa? ecDsa)
    {
        KeyId = keyId;
        Algorithm = algorithm;
        Rsa = rsa;
        EcDsa = ecDsa;
    }

    public string KeyId { get; }
    public string Algorithm { get; }
    public RSA? Rsa { get; }
    public ECDsa? EcDsa { get; }

    public void Dispose()
    {
        Rsa?.Dispose();
        EcDsa?.Dispose();
    }
}

/// <summary>
/// HTTP-backed JWKS key provider using Keycloak's OIDC discovery document
/// (<c>/.well-known/openid-configuration</c>) with TTL caching and refresh throttling.
/// </summary>
public sealed class KeycloakJwksKeyProvider : IJwksKeyProvider, IDisposable
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromHours(1);
    private static readonly TimeSpan MinRefreshInterval = TimeSpan.FromSeconds(30);

    private readonly HttpClient _httpClient;
    private readonly KeycloakOptions _options;
    private readonly TimeProvider _timeProvider;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);

    private IReadOnlyList<JwkSigningKey> _cachedKeys = [];
    private DateTimeOffset _expiresAt = DateTimeOffset.MinValue;
    private DateTimeOffset _lastRefreshAt = DateTimeOffset.MinValue;
    private Uri? _jwksUri;

    public KeycloakJwksKeyProvider(
        HttpClient httpClient,
        KeycloakOptions options,
        TimeProvider? timeProvider = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);
        _httpClient = httpClient;
        _options = options;
        _timeProvider = timeProvider ?? TimeProvider.System;
    }

    public async Task<IReadOnlyList<JwkSigningKey>> GetSigningKeysAsync(
        string? requiredKeyId = null,
        CancellationToken ct = default)
    {
        if (!_options.IsConfigured)
        {
            return [];
        }

        var now = _timeProvider.GetUtcNow();
        var currentKeys = _cachedKeys;
        var hasFreshCache = currentKeys.Count > 0 && now < _expiresAt;
        var hasMatchingKey = string.IsNullOrWhiteSpace(requiredKeyId) ||
                             currentKeys.Any(k => string.Equals(k.KeyId, requiredKeyId, StringComparison.Ordinal));

        if (hasFreshCache && hasMatchingKey)
        {
            return currentKeys;
        }

        await _refreshLock.WaitAsync(ct).ConfigureAwait(false);
        try
        {
            now = _timeProvider.GetUtcNow();
            hasFreshCache = _cachedKeys.Count > 0 && now < _expiresAt;
            hasMatchingKey = string.IsNullOrWhiteSpace(requiredKeyId) ||
                             _cachedKeys.Any(k => string.Equals(k.KeyId, requiredKeyId, StringComparison.Ordinal));

            if (hasFreshCache && hasMatchingKey)
            {
                return _cachedKeys;
            }

            if (_cachedKeys.Count > 0 && (now - _lastRefreshAt) < MinRefreshInterval)
            {
                return _cachedKeys;
            }

            _lastRefreshAt = now;
            var fetched = await FetchJwksAsync(ct).ConfigureAwait(false);
            if (fetched.Count > 0)
            {
                _cachedKeys = fetched;
                _expiresAt = now.Add(CacheDuration);
            }

            return _cachedKeys;
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    public static IReadOnlyList<JwkSigningKey> ParseJwksJson(string jwksJson)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jwksJson);

        using var doc = JsonDocument.Parse(jwksJson);
        if (!doc.RootElement.TryGetProperty("keys", out var keysElement) ||
            keysElement.ValueKind != JsonValueKind.Array)
        {
            return [];
        }

        var parsed = new List<JwkSigningKey>();
        foreach (var key in keysElement.EnumerateArray())
        {
            if (key.TryGetProperty("use", out var useEl) &&
                !string.Equals(useEl.GetString(), "sig", StringComparison.Ordinal))
            {
                continue;
            }

            var kid = key.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() ?? string.Empty : string.Empty;
            var kty = key.TryGetProperty("kty", out var ktyEl) ? ktyEl.GetString() ?? string.Empty : string.Empty;

            if (string.Equals(kty, "RSA", StringComparison.Ordinal) &&
                key.TryGetProperty("n", out var nEl) &&
                key.TryGetProperty("e", out var eEl))
            {
                var nBytes = Base64UrlHelper.Decode(nEl.GetString());
                var eBytes = Base64UrlHelper.Decode(eEl.GetString());
                if (nBytes is not null && eBytes is not null)
                {
                    var rsa = RSA.Create();
                    rsa.ImportParameters(new RSAParameters { Modulus = nBytes, Exponent = eBytes });
                    parsed.Add(new JwkSigningKey(kid, "RS256", rsa, null));
                }
            }
            else if (string.Equals(kty, "EC", StringComparison.Ordinal) &&
                     key.TryGetProperty("crv", out var crvEl) &&
                     string.Equals(crvEl.GetString(), "P-256", StringComparison.Ordinal) &&
                     key.TryGetProperty("x", out var xEl) &&
                     key.TryGetProperty("y", out var yEl))
            {
                var xBytes = Base64UrlHelper.Decode(xEl.GetString());
                var yBytes = Base64UrlHelper.Decode(yEl.GetString());
                if (xBytes is not null && yBytes is not null)
                {
                    var ecdsa = ECDsa.Create(new ECParameters
                    {
                        Curve = ECCurve.NamedCurves.nistP256,
                        Q = new ECPoint { X = xBytes, Y = yBytes }
                    });
                    parsed.Add(new JwkSigningKey(kid, "ES256", null, ecdsa));
                }
            }
        }

        return parsed;
    }

    private async Task<IReadOnlyList<JwkSigningKey>> FetchJwksAsync(CancellationToken ct)
    {
        _options.ValidateSecurityDefaults();
        var jwksUri = _jwksUri ?? await DiscoverJwksUriAsync(ct).ConfigureAwait(false);
        if (jwksUri is null)
        {
            return [];
        }

        _jwksUri = jwksUri;
        using var response = await _httpClient.GetAsync(jwksUri, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return [];
        }

        var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        return ParseJwksJson(json);
    }

    private async Task<Uri?> DiscoverJwksUriAsync(CancellationToken ct)
    {
        var discoveryUrl = $"{_options.Authority.TrimEnd('/')}/.well-known/openid-configuration";
        if (!Uri.TryCreate(discoveryUrl, UriKind.Absolute, out var discoveryUri))
        {
            return null;
        }

        using var response = await _httpClient.GetAsync(discoveryUri, ct).ConfigureAwait(false);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var json = await response.Content.ReadAsStringAsync(ct).ConfigureAwait(false);
        using var doc = JsonDocument.Parse(json);
        if (!doc.RootElement.TryGetProperty("jwks_uri", out var jwksEl))
        {
            return null;
        }

        var rawJwks = jwksEl.GetString();
        if (!Uri.TryCreate(rawJwks, UriKind.Absolute, out var jwksUri))
        {
            return null;
        }

        if (_options.RequireHttpsMetadata && jwksUri.Scheme != Uri.UriSchemeHttps)
        {
            return null;
        }

        return jwksUri;
    }

    public void Dispose()
    {
        _refreshLock.Dispose();
    }
}

internal static class Base64UrlHelper
{
    public static byte[]? Decode(string? segment)
    {
        if (string.IsNullOrEmpty(segment))
        {
            return null;
        }

        var base64 = segment.Replace('-', '+').Replace('_', '/');
        switch (base64.Length % 4)
        {
            case 2:
                base64 += "==";
                break;
            case 3:
                base64 += "=";
                break;
            case 1:
                return null;
        }

        try
        {
            return Convert.FromBase64String(base64);
        }
        catch (FormatException)
        {
            return null;
        }
    }
}
