namespace TicketFlow.Application.Ticketing;

using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;

/// <summary>
/// Issues a short-lived rotating Ed25519 QR token for an owned valid ticket (UC5 / DEV-20 / T04·T08·T25).
/// </summary>
public interface IIssueTicketQrHandler
{
    Task<Result<QrTokenDto>> HandleAsync(Guid ticketId, string requesterId, CancellationToken ct = default);
}
