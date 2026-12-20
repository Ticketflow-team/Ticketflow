namespace TicketFlow.Infrastructure.Ticketing;

/// <summary>
/// Configuration for crypto-agile ticket QR signing (DEV-19 / DEV-20 / T25).
/// Production keys come from Azure Key Vault / environment variables — never committed in code.
/// </summary>
public sealed class TicketingOptions
{
    public const string SectionName = "Ticketing";
    public const string DefaultAlgorithm = "Ed25519";
    public const string DefaultKeyId = "ed25519-k1";
    public const int DefaultRotationWindowSeconds = 30;

    public string SigningKeyId { get; set; } = DefaultKeyId;

    /// <summary>Base64-encoded 32-byte Ed25519 private seed (optional in dev/tests).</summary>
    public string? SigningKeyBase64 { get; set; }

    public int RotationWindowSeconds { get; set; } = DefaultRotationWindowSeconds;

    /// <summary>Previous/rotated Ed25519 public keys (kid -> Base64 32-byte raw public key) kept for verification.</summary>
    public Dictionary<string, string> PreviousPublicKeys { get; init; } = new(StringComparer.Ordinal);
}
