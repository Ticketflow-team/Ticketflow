namespace TicketFlow.Application.Ticketing;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;

/// <summary>
/// EF Core read-only queries for a client's tickets (AsNoTracking, strictly scoped to <c>ownerId</c> — anti-BOLA T04/T08).
/// </summary>
public sealed class TicketQueries : ITicketQueries
{
    private readonly IAppDbContext _db;

    public TicketQueries(IAppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<TicketDto>> GetMyTicketsAsync(string ownerId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);

        return await _db.Tickets.AsNoTracking()
            .Where(t => t.OwnerId == ownerId)
            .OrderByDescending(t => t.IssuedAt)
            .ThenBy(t => t.Id)
            .Select(t => new TicketDto(
                t.Id,
                t.OrderId,
                t.Status.ToString(),
                t.IssuedAt))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<TicketDto?> GetMyTicketAsync(Guid ticketId, string ownerId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ownerId);

        if (ticketId == Guid.Empty)
        {
            return null;
        }

        return await _db.Tickets.AsNoTracking()
            .Where(t => t.Id == ticketId && t.OwnerId == ownerId)
            .Select(t => new TicketDto(
                t.Id,
                t.OrderId,
                t.Status.ToString(),
                t.IssuedAt))
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
    }
}
