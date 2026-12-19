namespace TicketFlow.Integration.Tests.Identity;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TicketFlow.Application.Abstractions;
using TicketFlow.Infrastructure.Identity;

public class StrictJwtValidatorTests
{
    private const string Authority = "https://idp.ticketflow.test/realms/ticketflow";
    private const string Audience = "ticketflow-api";

    private sealed class StaticJwksProvider(IReadOnlyList<JwkSigningKey> keys) : IJwksKeyProvider
    {
        public Task<IReadOnlyList<JwkSigningKey>> GetSigningKeysAsync(
            string? requiredKeyId = null,
            CancellationToken ct = default) => Task.FromResult(keys);
    }

    private sealed class InMemoryTokenDenylist : ITokenDenylist
    {
        private readonly HashSet<string> _denied = new(StringComparer.Ordinal);

        public Task DenyAsync(string jti, TimeSpan ttl, CancellationToken ct = default)
        {
            _denied.Add(jti);
            return Task.CompletedTask;
        }

        public Task<bool> IsDeniedAsync(string jti, CancellationToken ct = default) =>
            Task.FromResult(_denied.Contains(jti));
    }

    private static KeycloakOptions CreateOptions() => new()
    {
        Authority = Authority,
        Audience = Audience,
        RequireHttpsMetadata = true
    };

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string CreateRsaToken(RSA rsa, string kid, string alg, object payload)
    {
        var headerJson = JsonSerializer.Serialize(new { alg, typ = "JWT", kid });
        var payloadJson = JsonSerializer.Serialize(payload);
        var headerSeg = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadSeg = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var unsigned = $"{headerSeg}.{payloadSeg}";

        if (alg == "none")
        {
            return $"{unsigned}.c2ln";
        }

        var sig = rsa.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64UrlEncode(sig)}";
    }

    private static string CreateEcdsaToken(ECDsa ecdsa, string kid, object payload)
    {
        var headerJson = JsonSerializer.Serialize(new { alg = "ES256", typ = "JWT", kid });
        var payloadJson = JsonSerializer.Serialize(payload);
        var headerSeg = Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
        var payloadSeg = Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
        var unsigned = $"{headerSeg}.{payloadSeg}";

        var sig = ecdsa.SignData(
            Encoding.ASCII.GetBytes(unsigned),
            HashAlgorithmName.SHA256,
            DSASignatureFormat.IeeeP1363FixedFieldConcatenation);
        return $"{unsigned}.{Base64UrlEncode(sig)}";
    }

    private static Dictionary<string, object?> ValidPayload(long? exp = null, string? iss = null, object? aud = null, string? sub = "user-001", string? jti = "jti-001", long? nbf = null)
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        var dict = new Dictionary<string, object?>
        {
            ["iss"] = iss ?? Authority,
            ["aud"] = aud ?? Audience,
            ["exp"] = exp ?? (now + 300),
            ["sub"] = sub,
            ["jti"] = jti,
            ["realm_access"] = new { roles = new[] { "customer" } }
        };
        if (nbf.HasValue)
        {
            dict["nbf"] = nbf.Value;
        }

        return dict;
    }

    [Fact]
    public async Task T09_ValidRs256Token_PassesAndExtractsPrincipal()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions());

        var token = CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload());
        var result = await validator.ValidateAsync(token);

        Assert.True(result.IsValid);
        Assert.NotNull(result.Principal);
        Assert.Equal("user-001", KeycloakClaimsExtractor.ExtractUserId(result.Principal));
        string[] expectedRoles = ["client"];
        Assert.Equal(expectedRoles, KeycloakClaimsExtractor.ExtractRoles(result.Principal));
    }

    [Fact]
    public async Task T09_ValidEs256Token_Passes()
    {
        using var ecdsa = ECDsa.Create(ECCurve.NamedCurves.nistP256);
        using var pubEc = ECDsa.Create(ecdsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("ec-1", "ES256", null, pubEc);
        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions());

        var token = CreateEcdsaToken(ecdsa, "ec-1", ValidPayload());
        var result = await validator.ValidateAsync(token);

        Assert.True(result.IsValid);
    }

    [Fact]
    public async Task T09_AlgNoneAndHs256_AreRejected()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions());

        var algNoneToken = CreateRsaToken(rsa, "rsa-1", "none", ValidPayload());
        var noneResult = await validator.ValidateAsync(algNoneToken);
        Assert.False(noneResult.IsValid);
        Assert.Equal("ALGORITHM_NOT_ALLOWED", noneResult.ErrorCode);

        var hs256Token = CreateRsaToken(rsa, "rsa-1", "HS256", ValidPayload());
        var hsResult = await validator.ValidateAsync(hs256Token);
        Assert.False(hsResult.IsValid);
        Assert.Equal("ALGORITHM_NOT_ALLOWED", hsResult.ErrorCode);
    }

    [Fact]
    public async Task T09_ForgedSignature_IsRejected()
    {
        using var trustedRsa = RSA.Create(2048);
        using var attackerRsa = RSA.Create(2048);
        using var pubTrusted = RSA.Create(trustedRsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubTrusted, null);
        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions());

        var forgedToken = CreateRsaToken(attackerRsa, "rsa-1", "RS256", ValidPayload());
        var result = await validator.ValidateAsync(forgedToken);

        Assert.False(result.IsValid);
        Assert.Equal("INVALID_SIGNATURE", result.ErrorCode);
    }

    [Fact]
    public async Task T09_WrongIssuerAudienceExpiredAndFutureNbf_AreRejected()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions());
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();

        var badIss = await validator.ValidateAsync(CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(iss: "https://evil.example")));
        Assert.Equal("INVALID_ISSUER", badIss.ErrorCode);

        var badAud = await validator.ValidateAsync(CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(aud: "other-api")));
        Assert.Equal("INVALID_AUDIENCE", badAud.ErrorCode);

        var expired = await validator.ValidateAsync(CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(exp: now - 120)));
        Assert.Equal("TOKEN_EXPIRED", expired.ErrorCode);

        var notYetValid = await validator.ValidateAsync(CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(nbf: now + 120)));
        Assert.Equal("TOKEN_NOT_YET_VALID", notYetValid.ErrorCode);

        var missingSub = await validator.ValidateAsync(CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(sub: "")));
        Assert.Equal("MISSING_SUB", missingSub.ErrorCode);
    }

    [Fact]
    public async Task T09_RevokedJtiInDenylist_IsRejected()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var denylist = new InMemoryTokenDenylist();
        await denylist.DenyAsync("jti-revoked", TimeSpan.FromMinutes(5));

        var validator = new StrictJwtValidator(new StaticJwksProvider([jwk]), CreateOptions(), denylist);
        var token = CreateRsaToken(rsa, "rsa-1", "RS256", ValidPayload(jti: "jti-revoked"));
        var result = await validator.ValidateAsync(token);

        Assert.False(result.IsValid);
        Assert.Equal("TOKEN_REVOKED", result.ErrorCode);
    }
}
