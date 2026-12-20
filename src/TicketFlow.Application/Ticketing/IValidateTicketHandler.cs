namespace TicketFlow.Application.Ticketing;

using TicketFlow.Application.Contracts;

/// <summary>
/// Validates a rotating Ed25519 QR ticket token presented to a venue controller (UC6 / DEV-20 / T25).
/// Enforces signature verification, per-ticket HMAC rotation proof, 30 s window expiry, and single-use consumption.
/// </summary>
public interface IValidateTicketHandler
{
    Task<TicketValidationResultDto> HandleAsync(
        string token,
        string controllerId,
        CancellationToken ct = default);
}
