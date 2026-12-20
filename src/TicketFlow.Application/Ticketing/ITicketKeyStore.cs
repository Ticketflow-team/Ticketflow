namespace TicketFlow.Application.Ticketing;

/// <summary>
/// Crypto-agile key store resolving active signing keys and trusted verification keys by <c>kid</c>/<c>alg</c> (DEV-19 / T25).
/// Supports seamless key rotation without invalidating previously issued active windows.
/// </summary>
public interface ITicketKeyStore
{
    string ActiveKeyId { get; }
    string ActiveAlgorithm { get; }

    byte[] GetActivePrivateKeySeed();
    byte[]? GetPublicKey(string keyId, string algorithm);
}
