namespace TicketFlow.Application.Ticketing;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Ticketing;

/// <summary>
/// Generates a 30-second rotating Ed25519 QR token bound to the ticket's per-ticket secret (UC5 / DEV-20).
/// Enforces server-side ownership (anti-BOLA T04/T08) and valid ticket status (fail-closed).
/// </summary>
public sealed class IssueTicketQrHandler : IIssueTicketQrHandler
{
    private readonly IAppDbContext _db;
    private readonly IRotatingTicketTokenService _tokenService;
    private readonly IClock _clock;

    public IssueTicketQrHandler(
        IAppDbContext db,
        IRotatingTicketTokenService tokenService,
        IClock clock)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _tokenService = tokenService;
        _clock = clock;
    }

    public async Task<Result<QrTokenDto>> HandleAsync(
        Guid ticketId,
        string requesterId,
        CancellationToken ct = default)
    {
        if (ticketId == Guid.Empty)
        {
            return Result.Fail<QrTokenDto>("INVALID_TICKET_ID", "Ticket identifier must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(requesterId))
        {
            return Result.Fail<QrTokenDto>("UNAUTHORIZED", "Authenticated owner identity is required.");
        }

        var ticket = await _db.Tickets.AsNoTracking()
            .FirstOrDefaultAsync(t => t.Id == ticketId, ct)
            .ConfigureAwait(false);

        if (ticket is null)
        {
            return Result.Fail<QrTokenDto>("TICKET_NOT_FOUND", "Ticket was not found.");
        }

        // Anti-BOLA (T04/T08) : seul le propriétaire du billet peut obtenir son QR rotatif.
        if (!string.Equals(ticket.OwnerId, requesterId, StringComparison.Ordinal))
        {
            return Result.Fail<QrTokenDto>("TICKET_FORBIDDEN", "Access to this ticket is forbidden.");
        }

        if (ticket.Status == TicketStatus.Used)
        {
            return Result.Fail<QrTokenDto>("TICKET_ALREADY_USED", "Ticket has already been scanned and used.");
        }

        if (ticket.Status == TicketStatus.Cancelled)
        {
            return Result.Fail<QrTokenDto>("TICKET_CANCELLED", "Cancelled ticket cannot generate a QR token.");
        }

        if (string.IsNullOrWhiteSpace(ticket.RotationSecret))
        {
            return Result.Fail<QrTokenDto>("TICKET_SECRET_MISSING", "Ticket rotation secret is not initialized.");
        }

        var token = _tokenService.IssueToken(ticket.Id, ticket.RotationSecret, _clock.UtcNow, out var expiresInSeconds);
        return Result.Ok(new QrTokenDto(token, expiresInSeconds));
    }
}
