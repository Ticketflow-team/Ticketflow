namespace TicketFlow.Infrastructure.Ticketing;

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Org.BouncyCastle.Crypto.Parameters;
using Org.BouncyCastle.Crypto.Signers;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ticketing;

/// <summary>
/// Crypto-agile Ed25519 rotating QR ticket signer and verifier (DEV-19 / DEV-20 / T25).
/// Token format: <c>base64url(header).base64url(payload).base64url(ed25519Sig)</c>.
/// Rejects <c>alg:none</c>, unknown algorithms, unknown <c>kid</c>, tampered bytes, and expired 30 s windows fail-closed.
/// </summary>
public sealed class Ed25519TicketSigner : IRotatingTicketTokenService
{
    private const int MaxTokenLength = 1024;
    private const int TokenVersion = 1;
    private const int SignatureLength = 64;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly ITicketKeyStore _keyStore;
    private readonly int _windowSeconds;

    public Ed25519TicketSigner(ITicketKeyStore keyStore, TicketingOptions? options = null)
    {
        ArgumentNullException.ThrowIfNull(keyStore);
        _keyStore = keyStore;

        var configuredWindow = options?.RotationWindowSeconds ?? TicketingOptions.DefaultRotationWindowSeconds;
        _windowSeconds = configuredWindow is >= 5 and <= 300
            ? configuredWindow
            : TicketingOptions.DefaultRotationWindowSeconds;
    }

    public int RotationWindowSeconds => _windowSeconds;

    public string IssueRotatingToken(Guid ticketId, DateTimeOffset now)
        => IssueToken(ticketId, string.Empty, now, out _);

    public TicketTokenCheck Verify(string token, DateTimeOffset now)
    {
        var result = VerifyToken(token, now);
        if (!result.SignatureValid || result.Expired || result.TicketId is null)
        {
            return new TicketTokenCheck(false, result.TicketId, result.Reason);
        }

        return new TicketTokenCheck(true, result.TicketId, "VALID");
    }

    public string IssueToken(Guid ticketId, string rotationSecret, DateTimeOffset now, out int expiresInSeconds)
    {
        if (ticketId == Guid.Empty)
        {
            throw new ArgumentException("TicketId must not be empty.", nameof(ticketId));
        }

        var nowUnix = now.ToUnixTimeSeconds();
        var window = nowUnix / _windowSeconds;
        var windowEnd = (window + 1) * _windowSeconds;
        expiresInSeconds = (int)Math.Max(1, windowEnd - nowUnix);

        var header = new TokenHeader(_keyStore.ActiveAlgorithm, _keyStore.ActiveKeyId, TokenVersion);
        var proof = string.IsNullOrEmpty(rotationSecret)
            ? string.Empty
            : ComputeRotationProof(ticketId, window, rotationSecret);
        var payload = new TokenPayload(ticketId.ToString("D"), window, windowEnd, proof);

        var headerB64 = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(header, JsonOptions));
        var payloadB64 = Base64UrlEncode(JsonSerializer.SerializeToUtf8Bytes(payload, JsonOptions));
        var signingInput = Encoding.ASCII.GetBytes($"{headerB64}.{payloadB64}");

        var seed = _keyStore.GetActivePrivateKeySeed();
        try
        {
            var signer = new Ed25519Signer();
            signer.Init(true, new Ed25519PrivateKeyParameters(seed, 0));
            signer.BlockUpdate(signingInput, 0, signingInput.Length);
            var sig = signer.GenerateSignature();
            return $"{headerB64}.{payloadB64}.{Base64UrlEncode(sig)}";
        }
        finally
        {
            CryptographicOperations.ZeroMemory(seed);
        }
    }

    public TicketTokenVerification VerifyToken(string token, DateTimeOffset now)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > MaxTokenLength)
        {
            return Invalid("INVALID_TOKEN_FORMAT");
        }

        var parts = token.Split('.');
        if (parts.Length != 3 ||
            string.IsNullOrEmpty(parts[0]) ||
            string.IsNullOrEmpty(parts[1]) ||
            string.IsNullOrEmpty(parts[2]))
        {
            return Invalid("INVALID_TOKEN_FORMAT");
        }

        if (!TryBase64UrlDecode(parts[0], out var headerBytes) ||
            !TryBase64UrlDecode(parts[1], out var payloadBytes) ||
            !TryBase64UrlDecode(parts[2], out var signatureBytes) ||
            signatureBytes.Length != SignatureLength)
        {
            return Invalid("INVALID_TOKEN_ENCODING");
        }

        TokenHeader? header;
        TokenPayload? payload;
        try
        {
            header = JsonSerializer.Deserialize<TokenHeader>(headerBytes, JsonOptions);
            payload = JsonSerializer.Deserialize<TokenPayload>(payloadBytes, JsonOptions);
        }
        catch (JsonException)
        {
            return Invalid("INVALID_TOKEN_JSON");
        }

        if (header is null ||
            header.Version != TokenVersion ||
            !string.Equals(header.Algorithm, TicketingOptions.DefaultAlgorithm, StringComparison.Ordinal) ||
            string.IsNullOrWhiteSpace(header.KeyId))
        {
            return Invalid("UNSUPPORTED_ALGORITHM_OR_HEADER");
        }

        var publicKeyBytes = _keyStore.GetPublicKey(header.KeyId, header.Algorithm);
        if (publicKeyBytes is null)
        {
            return Invalid("UNKNOWN_KEY_ID");
        }

        var signingInput = Encoding.ASCII.GetBytes($"{parts[0]}.{parts[1]}");
        var verifier = new Ed25519Signer();
        verifier.Init(false, new Ed25519PublicKeyParameters(publicKeyBytes, 0));
        verifier.BlockUpdate(signingInput, 0, signingInput.Length);

        if (!verifier.VerifySignature(signatureBytes))
        {
            return Invalid("INVALID_SIGNATURE");
        }

        if (payload is null || !Guid.TryParseExact(payload.TicketId, "D", out var ticketId) || ticketId == Guid.Empty)
        {
            return Invalid("INVALID_TICKET_ID");
        }

        var nowUnix = now.ToUnixTimeSeconds();
        var nowWindow = nowUnix / _windowSeconds;
        var expired = payload.Window != nowWindow || nowUnix >= payload.ExpiresAtUnix;

        if (expired)
        {
            return new TicketTokenVerification(
                SignatureValid: true,
                Expired: true,
                TicketId: ticketId,
                Window: payload.Window,
                KeyId: header.KeyId,
                Algorithm: header.Algorithm,
                RotationProof: payload.Mac,
                Reason: "TICKET_QR_EXPIRED");
        }

        return new TicketTokenVerification(
            SignatureValid: true,
            Expired: false,
            TicketId: ticketId,
            Window: payload.Window,
            KeyId: header.KeyId,
            Algorithm: header.Algorithm,
            RotationProof: payload.Mac,
            Reason: "VALID");
    }

    public bool VerifyRotationProof(TicketTokenVerification verification, string rotationSecret)
    {
        ArgumentNullException.ThrowIfNull(verification);

        if (!verification.SignatureValid ||
            verification.TicketId is null ||
            string.IsNullOrEmpty(verification.RotationProof) ||
            string.IsNullOrEmpty(rotationSecret))
        {
            return false;
        }

        var expected = ComputeRotationProof(verification.TicketId.Value, verification.Window, rotationSecret);
        var expectedBytes = Encoding.ASCII.GetBytes(expected);
        var actualBytes = Encoding.ASCII.GetBytes(verification.RotationProof);

        return expectedBytes.Length == actualBytes.Length &&
               CryptographicOperations.FixedTimeEquals(expectedBytes, actualBytes);
    }

    private static string ComputeRotationProof(Guid ticketId, long window, string rotationSecret)
    {
        var keyBytes = Encoding.UTF8.GetBytes(rotationSecret);
        var message = Encoding.UTF8.GetBytes($"{ticketId:D}:{window}");
        var mac = HMACSHA256.HashData(keyBytes, message);
        return Base64UrlEncode(mac);
    }

    private static TicketTokenVerification Invalid(string reason)
        => new(false, false, null, 0, null, null, null, reason);

    private static string Base64UrlEncode(byte[] bytes)
        => Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

    private static bool TryBase64UrlDecode(string input, out byte[] bytes)
    {
        bytes = [];
        var padded = input.Replace('-', '+').Replace('_', '/');
        switch (padded.Length % 4)
        {
            case 2:
                padded += "==";
                break;
            case 3:
                padded += "=";
                break;
            case 1:
                return false;
        }

        try
        {
            bytes = Convert.FromBase64String(padded);
            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private sealed record TokenHeader(
        [property: JsonPropertyName("alg")] string Algorithm,
        [property: JsonPropertyName("kid")] string KeyId,
        [property: JsonPropertyName("v")] int Version);

    private sealed record TokenPayload(
        [property: JsonPropertyName("tid")] string TicketId,
        [property: JsonPropertyName("win")] long Window,
        [property: JsonPropertyName("exp")] long ExpiresAtUnix,
        [property: JsonPropertyName("mac")] string Mac);
}
