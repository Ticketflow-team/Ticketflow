using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Org.BouncyCastle.Crypto.Parameters;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ticketing;
using TicketFlow.Infrastructure.Ticketing;

namespace TicketFlow.Integration.Tests;

public class Ed25519TicketSignerTests
{
    private static readonly DateTimeOffset BaseTime = new(2026, 12, 20, 14, 0, 0, TimeSpan.Zero);

    private sealed record SignerFixture(
        Ed25519TicketKeyStore Store,
        Ed25519TicketSigner Signer,
        byte[] Seed);

    private static SignerFixture CreateSigner(
        string keyId = "ed25519-k1",
        int windowSeconds = 30,
        Dictionary<string, string>? previousPublicKeys = null)
    {
        var seed = RandomNumberGenerator.GetBytes(32);
        var options = new TicketingOptions
        {
            SigningKeyId = keyId,
            SigningKeyBase64 = Convert.ToBase64String(seed),
            RotationWindowSeconds = windowSeconds
        };

        if (previousPublicKeys is not null)
        {
            foreach (var (kid, pub) in previousPublicKeys)
            {
                options.PreviousPublicKeys[kid] = pub;
            }
        }

        var keyStore = new Ed25519TicketKeyStore(options);
        var signer = new Ed25519TicketSigner(keyStore, options);
        return new SignerFixture(keyStore, signer, seed);
    }

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static string BuildTokenWithHeader(object header, string payloadB64, string sigB64)
    {
        var headerB64 = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(header));
        return $"{headerB64}.{payloadB64}.{sigB64}";
    }

    [Fact]
    public void IssueAndVerify_ValidToken_SucceedsAndPreservesITicketSignerContract()
    {
        var (_, signer, _) = CreateSigner();
        var ticketId = Guid.NewGuid();

        var token = signer.IssueRotatingToken(ticketId, BaseTime);
        var check = signer.Verify(token, BaseTime.AddSeconds(10));

        Assert.True(check.Valid);
        Assert.Equal(ticketId, check.TicketId);
        Assert.Equal("VALID", check.Reason);
    }

    [Fact]
    public void IssueToken_WithRotationSecret_VerifyRotationProofSucceeds()
    {
        var (_, signer, _) = CreateSigner();
        var ticketId = Guid.NewGuid();
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        var token = signer.IssueToken(ticketId, secret, BaseTime, out var expiresInSeconds);
        var verification = signer.VerifyToken(token, BaseTime.AddSeconds(5));

        Assert.InRange(expiresInSeconds, 1, 30);
        Assert.True(verification.SignatureValid);
        Assert.False(verification.Expired);
        Assert.Equal(ticketId, verification.TicketId);
        Assert.True(signer.VerifyRotationProof(verification, secret));
    }

    [Fact]
    public void KeyRotation_PreviousPublicKey_StillVerifiesTokenSignedWithOldKey()
    {
        var oldSeed = RandomNumberGenerator.GetBytes(32);
        var oldOptions = new TicketingOptions
        {
            SigningKeyId = "ed25519-k1",
            SigningKeyBase64 = Convert.ToBase64String(oldSeed)
        };
        var oldKeyStore = new Ed25519TicketKeyStore(oldOptions);
        var oldSigner = new Ed25519TicketSigner(oldKeyStore, oldOptions);

        var ticketId = Guid.NewGuid();
        var tokenFromOldKey = oldSigner.IssueRotatingToken(ticketId, BaseTime);

        var oldPublicKey = new Ed25519PrivateKeyParameters(oldSeed, 0).GeneratePublicKey().GetEncoded();
        var (_, rotatedSigner, _) = CreateSigner(
            keyId: "ed25519-k2",
            previousPublicKeys: new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["ed25519-k1"] = Convert.ToBase64String(oldPublicKey)
            });

        var result = rotatedSigner.VerifyToken(tokenFromOldKey, BaseTime.AddSeconds(5));
        Assert.True(result.SignatureValid);
        Assert.False(result.Expired);
        Assert.Equal("ed25519-k1", result.KeyId);
        Assert.Equal(ticketId, result.TicketId);
    }

    [Fact]
    public void VerifyToken_RejectsAlgNone()
    {
        var (_, signer, _) = CreateSigner();
        var parts = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime).Split('.');
        var forged = BuildTokenWithHeader(new { alg = "none", kid = "ed25519-k1", v = 1 }, parts[1], parts[2]);

        var result = signer.VerifyToken(forged, BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("UNSUPPORTED_ALGORITHM_OR_HEADER", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsUnknownAlgorithm()
    {
        var (_, signer, _) = CreateSigner();
        var parts = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime).Split('.');
        var forged = BuildTokenWithHeader(new { alg = "HS256", kid = "ed25519-k1", v = 1 }, parts[1], parts[2]);

        var result = signer.VerifyToken(forged, BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("UNSUPPORTED_ALGORITHM_OR_HEADER", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsUnknownKeyId()
    {
        var (_, signer, _) = CreateSigner();
        var parts = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime).Split('.');
        var forged = BuildTokenWithHeader(new { alg = "Ed25519", kid = "ed25519-unknown", v = 1 }, parts[1], parts[2]);

        var result = signer.VerifyToken(forged, BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("UNKNOWN_KEY_ID", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsTamperedPayload()
    {
        var (_, signer, _) = CreateSigner();
        var parts = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime).Split('.');
        var tamperedPayload = Base64UrlEncode(Encoding.UTF8.GetBytes(
            JsonSerializer.Serialize(new
            {
                tid = Guid.NewGuid().ToString("D"),
                win = BaseTime.ToUnixTimeSeconds() / 30,
                exp = ((BaseTime.ToUnixTimeSeconds() / 30) + 1) * 30,
                mac = string.Empty
            })));

        var result = signer.VerifyToken($"{parts[0]}.{tamperedPayload}.{parts[2]}", BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("INVALID_SIGNATURE", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsTamperedSignature()
    {
        var (_, signer, _) = CreateSigner();
        var parts = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime).Split('.');
        var sig = RandomNumberGenerator.GetBytes(64);
        var forged = $"{parts[0]}.{parts[1]}.{Base64UrlEncode(sig)}";

        var result = signer.VerifyToken(forged, BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("INVALID_SIGNATURE", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsExpiredWindow()
    {
        var (_, signer, _) = CreateSigner();
        var ticketId = Guid.NewGuid();
        var token = signer.IssueRotatingToken(ticketId, BaseTime);

        var verification = signer.VerifyToken(token, BaseTime.AddSeconds(30));
        var check = signer.Verify(token, BaseTime.AddSeconds(30));

        Assert.True(verification.SignatureValid);
        Assert.True(verification.Expired);
        Assert.Equal("TICKET_QR_EXPIRED", verification.Reason);
        Assert.False(check.Valid);
        Assert.Equal("TICKET_QR_EXPIRED", check.Reason);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("only-one-part")]
    [InlineData("a.b")]
    [InlineData("a.b.c.d")]
    [InlineData("..")]
    public void VerifyToken_RejectsMalformedToken(string token)
    {
        var (_, signer, _) = CreateSigner();
        var result = signer.VerifyToken(token, BaseTime);

        Assert.False(result.SignatureValid);
        Assert.Equal("INVALID_TOKEN_FORMAT", result.Reason);
    }

    [Fact]
    public void VerifyToken_RejectsOversizedToken()
    {
        var (_, signer, _) = CreateSigner();
        var oversized = new string('a', 1025);

        var result = signer.VerifyToken(oversized, BaseTime);
        Assert.False(result.SignatureValid);
        Assert.Equal("INVALID_TOKEN_FORMAT", result.Reason);
    }

    [Fact]
    public void VerifyRotationProof_RejectsWrongSecretOrEmptyProof()
    {
        var (_, signer, _) = CreateSigner();
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var wrongSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        var tokenWithProof = signer.IssueToken(Guid.NewGuid(), secret, BaseTime, out _);
        var verificationWithProof = signer.VerifyToken(tokenWithProof, BaseTime);
        Assert.False(signer.VerifyRotationProof(verificationWithProof, wrongSecret));
        Assert.False(signer.VerifyRotationProof(verificationWithProof, string.Empty));

        var tokenWithoutProof = signer.IssueRotatingToken(Guid.NewGuid(), BaseTime);
        var verificationWithoutProof = signer.VerifyToken(tokenWithoutProof, BaseTime);
        Assert.False(signer.VerifyRotationProof(verificationWithoutProof, secret));
    }

    [Fact]
    public void KeyStore_RejectsInvalidKeyLengths()
    {
        var shortSeedOptions = new TicketingOptions
        {
            SigningKeyBase64 = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16))
        };
        Assert.Throws<InvalidOperationException>(() => new Ed25519TicketKeyStore(shortSeedOptions));

        var badPreviousPubOptions = new TicketingOptions
        {
            SigningKeyBase64 = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32))
        };
        badPreviousPubOptions.PreviousPublicKeys["old-k1"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(16));
        Assert.Throws<InvalidOperationException>(() => new Ed25519TicketKeyStore(badPreviousPubOptions));
    }

    [Fact]
    public void KeyStore_WithoutConfiguredSeed_GeneratesEphemeralKeyAndSigns()
    {
        var keyStore = new Ed25519TicketKeyStore(new TicketingOptions());
        var signer = new Ed25519TicketSigner(keyStore);
        var ticketId = Guid.NewGuid();

        var token = signer.IssueRotatingToken(ticketId, BaseTime);
        Assert.True(signer.Verify(token, BaseTime).Valid);
    }

    [Fact]
    public void Signer_OutOfRangeWindow_FallsBackToDefault30Seconds()
    {
        var (_, signerLow, _) = CreateSigner(windowSeconds: 1);
        var (_, signerHigh, _) = CreateSigner(windowSeconds: 600);

        Assert.Equal(30, signerLow.RotationWindowSeconds);
        Assert.Equal(30, signerHigh.RotationWindowSeconds);
    }

    [Fact]
    public void IssueToken_RejectsEmptyTicketId()
    {
        var (_, signer, _) = CreateSigner();
        Assert.Throws<ArgumentException>(() => signer.IssueRotatingToken(Guid.Empty, BaseTime));
    }

    [Fact]
    public void AddTicketingInfrastructure_RegistersAllContractsFromConfiguration()
    {
        var seed = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Ticketing:SigningKeyId"] = "ed25519-cfg",
                ["Ticketing:SigningKeyBase64"] = seed,
                ["Ticketing:RotationWindowSeconds"] = "30"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddTicketingInfrastructure(config);

        using var provider = services.BuildServiceProvider();
        var keyStore = provider.GetRequiredService<ITicketKeyStore>();
        var rotating = provider.GetRequiredService<IRotatingTicketTokenService>();
        var ticketSigner = provider.GetRequiredService<ITicketSigner>();

        Assert.Equal("ed25519-cfg", keyStore.ActiveKeyId);
        Assert.Same(rotating, ticketSigner);

        var token = ticketSigner.IssueRotatingToken(Guid.NewGuid(), BaseTime);
        Assert.True(ticketSigner.Verify(token, BaseTime).Valid);
    }
}
