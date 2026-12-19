namespace TicketFlow.Application.Identity;

using System.Security.Claims;

/// <summary>
/// Outcome of strict JWT bearer token validation (DEV-08 / T05 / T09).
/// </summary>
public sealed record JwtValidationResult(
    bool IsValid,
    ClaimsPrincipal? Principal,
    string? ErrorCode,
    string? ErrorMessage)
{
    public static JwtValidationResult Success(ClaimsPrincipal principal) =>
        new(true, principal, null, null);

    public static JwtValidationResult Failure(string errorCode, string errorMessage) =>
        new(false, null, errorCode, errorMessage);
}

/// <summary>
/// Strict JWT validation port verifying signature, RS256/ES256 allowlist, issuer, audience,
/// lifetime, subject, and optional <c>jti</c> revocation denylist (DEV-08).
/// </summary>
public interface IJwtTokenValidator
{
    Task<JwtValidationResult> ValidateAsync(string token, CancellationToken ct = default);
}
