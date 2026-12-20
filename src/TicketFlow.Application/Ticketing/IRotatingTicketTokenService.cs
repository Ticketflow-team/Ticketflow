namespace TicketFlow.Application.Ticketing;

using TicketFlow.Application.Abstractions;

/// <summary>
/// Extended contract for 30-second rotating, Ed25519-signed QR ticket tokens bound to each ticket's secret (DEV-19 / DEV-20 / T25).
/// </summary>
public interface IRotatingTicketTokenService : ITicketSigner
{
    /// <summary>Window duration in seconds for QR token rotation.</summary>
    int RotationWindowSeconds { get; }

    /// <summary>Issues a signed rotating QR token bound to the ticket's per-ticket rotation secret.</summary>
    string IssueToken(Guid ticketId, string rotationSecret, DateTimeOffset now, out int expiresInSeconds);

    /// <summary>Verifies header allowlist (<c>alg</c>/<c>kid</c>), Ed25519 signature, and 30 s window expiry.</summary>
    TicketTokenVerification VerifyToken(string token, DateTimeOffset now);

    /// <summary>Verifies the per-ticket HMAC rotation proof in constant time.</summary>
    bool VerifyRotationProof(TicketTokenVerification verification, string rotationSecret);
}

public sealed record TicketTokenVerification(
    bool SignatureValid,
    bool Expired,
    Guid? TicketId,
    long Window,
    string? KeyId,
    string? Algorithm,
    string? RotationProof,
    string Reason);
