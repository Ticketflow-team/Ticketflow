namespace TicketFlow.Infrastructure.Identity;

using System.Globalization;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Identity;

/// <summary>
/// Strict JWT validator implementing DEV-08 (T05 / T09):
/// - Allowlist strictly restricted to <c>RS256</c> and <c>ES256</c> (rejects <c>none</c>, <c>HS256</c>, etc.)
/// - Cryptographic signature verified via trusted JWKS keys
/// - Exact <c>iss</c> and <c>aud</c> validation
/// - Mandatory <c>exp</c> and <c>sub</c> validation with bounded clock skew (30s)
/// - Revoked <c>jti</c> rejection via <see cref="ITokenDenylist"/> (fail-closed)
/// </summary>
public sealed class StrictJwtValidator : IJwtTokenValidator
{
    public const string AlgRs256 = "RS256";
    public const string AlgEs256 = "ES256";
    public static readonly TimeSpan DefaultClockSkew = TimeSpan.FromSeconds(30);

    private static readonly HashSet<string> AllowedAlgorithms = new(StringComparer.Ordinal)
    {
        AlgRs256,
        AlgEs256
    };

    private readonly IJwksKeyProvider _keyProvider;
    private readonly KeycloakOptions _options;
    private readonly ITokenDenylist? _tokenDenylist;
    private readonly TimeProvider _timeProvider;
    private readonly TimeSpan _clockSkew;

    public StrictJwtValidator(
        IJwksKeyProvider keyProvider,
        KeycloakOptions options,
        ITokenDenylist? tokenDenylist = null,
        TimeProvider? timeProvider = null,
        TimeSpan? clockSkew = null)
    {
        ArgumentNullException.ThrowIfNull(keyProvider);
        ArgumentNullException.ThrowIfNull(options);

        _keyProvider = keyProvider;
        _options = options;
        _tokenDenylist = tokenDenylist;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _clockSkew = clockSkew ?? DefaultClockSkew;
    }

    public async Task<JwtValidationResult> ValidateAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token))
        {
            return JwtValidationResult.Failure("MISSING_TOKEN", "Bearer token is empty.");
        }

        if (!_options.IsConfigured)
        {
            return JwtValidationResult.Failure("OIDC_NOT_CONFIGURED", "Keycloak authority is not configured.");
        }

        var parts = token.Split('.');
        if (parts.Length != 3 ||
            string.IsNullOrWhiteSpace(parts[0]) ||
            string.IsNullOrWhiteSpace(parts[1]) ||
            string.IsNullOrWhiteSpace(parts[2]))
        {
            return JwtValidationResult.Failure("MALFORMED_TOKEN", "Token must contain three dot-separated segments.");
        }

        var headerBytes = Base64UrlHelper.Decode(parts[0]);
        var payloadBytes = Base64UrlHelper.Decode(parts[1]);
        if (headerBytes is null || payloadBytes is null)
        {
            return JwtValidationResult.Failure("MALFORMED_TOKEN", "Token segments contain invalid Base64Url encoding.");
        }

        string? alg;
        string? kid;
        try
        {
            using var headerDoc = JsonDocument.Parse(headerBytes);
            if (headerDoc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return JwtValidationResult.Failure("MALFORMED_HEADER", "JWT header must be a JSON object.");
            }

            alg = headerDoc.RootElement.TryGetProperty("alg", out var algEl) ? algEl.GetString() : null;
            kid = headerDoc.RootElement.TryGetProperty("kid", out var kidEl) ? kidEl.GetString() : null;
        }
        catch (JsonException)
        {
            return JwtValidationResult.Failure("MALFORMED_HEADER", "JWT header is not valid JSON.");
        }

        if (string.IsNullOrEmpty(alg) || !AllowedAlgorithms.Contains(alg))
        {
            return JwtValidationResult.Failure(
                "ALGORITHM_NOT_ALLOWED",
                "JWT signing algorithm is not in the approved RS256/ES256 allowlist.");
        }

        var signatureBytes = Base64UrlHelper.Decode(parts[2]);
        if (signatureBytes is null)
        {
            return JwtValidationResult.Failure("MALFORMED_TOKEN", "Token signature contains invalid Base64Url encoding.");
        }

        var keys = await _keyProvider.GetSigningKeysAsync(kid, ct).ConfigureAwait(false);
        if (keys.Count == 0)
        {
            return JwtValidationResult.Failure("SIGNING_KEYS_UNAVAILABLE", "No trusted JWKS signing keys available.");
        }

        var signedData = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        if (!VerifyWithAnyMatchingKey(keys, alg, kid, signedData, signatureBytes))
        {
            return JwtValidationResult.Failure("INVALID_SIGNATURE", "JWT signature verification failed.");
        }

        return await ValidateClaimsAsync(payloadBytes, ct).ConfigureAwait(false);
    }

    private static bool VerifyWithAnyMatchingKey(
        IReadOnlyList<JwkSigningKey> keys,
        string alg,
        string? kid,
        byte[] signedData,
        byte[] signatureBytes)
    {
        foreach (var key in keys)
        {
            if (!string.Equals(key.Algorithm, alg, StringComparison.Ordinal))
            {
                continue;
            }

            if (!string.IsNullOrEmpty(kid) && !string.Equals(key.KeyId, kid, StringComparison.Ordinal))
            {
                continue;
            }

            if (alg == AlgRs256 && key.Rsa is not null)
            {
                if (key.Rsa.VerifyData(signedData, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1))
                {
                    return true;
                }
            }
            else if (alg == AlgEs256 && key.EcDsa is not null)
            {
                if (key.EcDsa.VerifyData(
                        signedData,
                        signatureBytes,
                        HashAlgorithmName.SHA256,
                        DSASignatureFormat.IeeeP1363FixedFieldConcatenation))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private async Task<JwtValidationResult> ValidateClaimsAsync(byte[] payloadBytes, CancellationToken ct)
    {
        JsonDocument payloadDoc;
        try
        {
            payloadDoc = JsonDocument.Parse(payloadBytes);
        }
        catch (JsonException)
        {
            return JwtValidationResult.Failure("MALFORMED_PAYLOAD", "JWT payload is not valid JSON.");
        }

        using (payloadDoc)
        {
            var root = payloadDoc.RootElement;
            if (root.ValueKind != JsonValueKind.Object)
            {
                return JwtValidationResult.Failure("MALFORMED_PAYLOAD", "JWT payload must be a JSON object.");
            }

            var expectedIssuer = _options.GetEffectiveIssuer();
            var actualIssuer = root.TryGetProperty("iss", out var issEl) ? issEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(actualIssuer) ||
                !string.Equals(actualIssuer.TrimEnd('/'), expectedIssuer, StringComparison.Ordinal))
            {
                return JwtValidationResult.Failure("INVALID_ISSUER", "JWT issuer does not match the configured realm.");
            }

            if (!HasValidAudience(root, _options.Audience))
            {
                return JwtValidationResult.Failure("INVALID_AUDIENCE", "JWT audience does not include the TicketFlow API.");
            }

            var now = _timeProvider.GetUtcNow();

            if (!TryGetUnixSeconds(root, "exp", out var expSeconds))
            {
                return JwtValidationResult.Failure("MISSING_EXP", "JWT expiration claim (exp) is required.");
            }

            var expUtc = DateTimeOffset.FromUnixTimeSeconds(expSeconds);
            if (now > expUtc.Add(_clockSkew))
            {
                return JwtValidationResult.Failure("TOKEN_EXPIRED", "JWT token has expired.");
            }

            if (TryGetUnixSeconds(root, "nbf", out var nbfSeconds))
            {
                var nbfUtc = DateTimeOffset.FromUnixTimeSeconds(nbfSeconds);
                if (now < nbfUtc.Subtract(_clockSkew))
                {
                    return JwtValidationResult.Failure("TOKEN_NOT_YET_VALID", "JWT token is not yet valid.");
                }
            }

            var sub = root.TryGetProperty("sub", out var subEl) ? subEl.GetString() : null;
            if (string.IsNullOrWhiteSpace(sub))
            {
                return JwtValidationResult.Failure("MISSING_SUB", "JWT subject claim (sub) is required.");
            }

            var jti = root.TryGetProperty("jti", out var jtiEl) ? jtiEl.GetString() : null;
            if (_tokenDenylist is not null && !string.IsNullOrWhiteSpace(jti))
            {
                var isDenied = await _tokenDenylist.IsDeniedAsync(jti.Trim(), ct).ConfigureAwait(false);
                if (isDenied)
                {
                    return JwtValidationResult.Failure("TOKEN_REVOKED", "JWT token has been revoked.");
                }
            }

            var claims = BuildClaims(root);
            var identity = new ClaimsIdentity(claims, authenticationType: "Bearer", nameType: "sub", roleType: ClaimTypes.Role);
            return JwtValidationResult.Success(new ClaimsPrincipal(identity));
        }
    }

    private static bool HasValidAudience(JsonElement root, string expectedAudience)
    {
        if (string.IsNullOrWhiteSpace(expectedAudience) ||
            !root.TryGetProperty("aud", out var audEl))
        {
            return false;
        }

        if (audEl.ValueKind == JsonValueKind.String)
        {
            return string.Equals(audEl.GetString(), expectedAudience, StringComparison.Ordinal);
        }

        if (audEl.ValueKind == JsonValueKind.Array)
        {
            foreach (var item in audEl.EnumerateArray())
            {
                if (item.ValueKind == JsonValueKind.String &&
                    string.Equals(item.GetString(), expectedAudience, StringComparison.Ordinal))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private static bool TryGetUnixSeconds(JsonElement root, string propertyName, out long seconds)
    {
        seconds = 0;
        if (!root.TryGetProperty(propertyName, out var el))
        {
            return false;
        }

        return el.ValueKind == JsonValueKind.Number && el.TryGetInt64(out seconds);
    }

    private static List<Claim> BuildClaims(JsonElement root)
    {
        var claims = new List<Claim>();
        foreach (var prop in root.EnumerateObject())
        {
            switch (prop.Value.ValueKind)
            {
                case JsonValueKind.String:
                    claims.Add(new Claim(prop.Name, prop.Value.GetString() ?? string.Empty));
                    break;
                case JsonValueKind.Number:
                    claims.Add(new Claim(prop.Name, prop.Value.GetRawText(), ClaimValueTypes.Integer64));
                    break;
                case JsonValueKind.True:
                case JsonValueKind.False:
                    claims.Add(new Claim(prop.Name, prop.Value.GetBoolean().ToString(CultureInfo.InvariantCulture)));
                    break;
                case JsonValueKind.Object:
                case JsonValueKind.Array:
                    claims.Add(new Claim(prop.Name, prop.Value.GetRawText(), "JSON"));
                    break;
                default:
                    break;
            }
        }

        return claims;
    }
}
