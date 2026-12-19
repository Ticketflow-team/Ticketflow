namespace TicketFlow.Application.Identity;

/// <summary>
/// Outcome of a privacy-preserving Have I Been Pwned (HIBP) k-anonymity password check (DEV-10 / T01).
/// </summary>
public sealed record HibpCheckResult(
    bool IsCompromised,
    int BreachCount,
    bool CheckPerformed);

/// <summary>
/// Checks whether a candidate password appears in known breaches using k-anonymity.
/// Implementations must NEVER transmit raw passwords or full hashes to external services.
/// </summary>
public interface IHibpPasswordChecker
{
    Task<HibpCheckResult> CheckPasswordAsync(string password, CancellationToken ct = default);
}
