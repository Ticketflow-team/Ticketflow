namespace TicketFlow.Application.Ticketing;

using TicketFlow.Application.Contracts;

/// <summary>
/// Read-only queries for a client's own tickets (UC5 / DEV-20 / anti-BOLA T04·T08).
/// </summary>
public interface ITicketQueries
{
    Task<IReadOnlyList<TicketDto>> GetMyTicketsAsync(string ownerId, CancellationToken ct = default);

    Task<TicketDto?> GetMyTicketAsync(Guid ticketId, string ownerId, CancellationToken ct = default);
}
