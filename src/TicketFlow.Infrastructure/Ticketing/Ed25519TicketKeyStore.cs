namespace TicketFlow.Infrastructure.Ticketing;

using System.Security.Cryptography;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Crypto.Parameters;
using TicketFlow.Application.Ticketing;

/// <summary>
/// In-memory crypto-agile Ed25519 key store backed by configuration / Key Vault (DEV-19 / T25).
/// Generates an ephemeral random seed when no key is configured (dev/CI/tests) — never uses hardcoded keys.
/// </summary>
public sealed class Ed25519TicketKeyStore : ITicketKeyStore
{
    private const int Ed25519KeyLength = 32;

    private static readonly Action<ILogger, string, Exception?> LogEphemeralKeyGenerated =
        LoggerMessage.Define<string>(
            LogLevel.Warning,
            new EventId(1901, nameof(LogEphemeralKeyGenerated)),
            "No Ticketing:SigningKeyBase64 configured; generated ephemeral Ed25519 key {KeyId} for this process.");

    private readonly byte[] _activePrivateSeed;
    private readonly Dictionary<string, byte[]> _publicKeys = new(StringComparer.Ordinal);

    public Ed25519TicketKeyStore(TicketingOptions options, ILogger<Ed25519TicketKeyStore>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(options);

        ActiveAlgorithm = TicketingOptions.DefaultAlgorithm;
        ActiveKeyId = string.IsNullOrWhiteSpace(options.SigningKeyId)
            ? TicketingOptions.DefaultKeyId
            : options.SigningKeyId.Trim();

        if (!string.IsNullOrWhiteSpace(options.SigningKeyBase64))
        {
            var seed = Convert.FromBase64String(options.SigningKeyBase64);
            if (seed.Length != Ed25519KeyLength)
            {
                throw new InvalidOperationException(
                    $"Ed25519 signing seed must be exactly {Ed25519KeyLength} bytes (got {seed.Length}).");
            }

            _activePrivateSeed = seed;
        }
        else
        {
            _activePrivateSeed = RandomNumberGenerator.GetBytes(Ed25519KeyLength);
            if (logger is not null)
            {
                LogEphemeralKeyGenerated(logger, ActiveKeyId, null);
            }
        }

        var privateParams = new Ed25519PrivateKeyParameters(_activePrivateSeed, 0);
        _publicKeys[ActiveKeyId] = privateParams.GeneratePublicKey().GetEncoded();

        foreach (var (kid, pubBase64) in options.PreviousPublicKeys)
        {
            if (string.IsNullOrWhiteSpace(kid) || string.IsNullOrWhiteSpace(pubBase64))
            {
                continue;
            }

            var pubBytes = Convert.FromBase64String(pubBase64);
            if (pubBytes.Length != Ed25519KeyLength)
            {
                throw new InvalidOperationException(
                    $"Ed25519 public key for '{kid}' must be exactly {Ed25519KeyLength} bytes.");
            }

            _publicKeys[kid.Trim()] = pubBytes;
        }
    }

    public string ActiveKeyId { get; }
    public string ActiveAlgorithm { get; }

    public byte[] GetActivePrivateKeySeed() => (byte[])_activePrivateSeed.Clone();

    public byte[]? GetPublicKey(string keyId, string algorithm)
    {
        if (!string.Equals(algorithm, ActiveAlgorithm, StringComparison.Ordinal))
        {
            return null;
        }

        if (string.IsNullOrWhiteSpace(keyId))
        {
            return null;
        }

        return _publicKeys.TryGetValue(keyId, out var pub) ? (byte[])pub.Clone() : null;
    }
}
