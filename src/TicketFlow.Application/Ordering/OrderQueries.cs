namespace TicketFlow.Application.Ordering;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;

/// <summary>
/// Implémentation EF des requêtes commandes (lecture seule, AsNoTracking, projection DTO).
/// Aucune dépendance provider-spécifique → reste dans Application.
/// </summary>
public sealed class OrderQueries : IOrderQueries
{
    private readonly IAppDbContext _db;

    public OrderQueries(IAppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<OrderDto>> GetMyOrdersAsync(string buyerId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(buyerId);

        return await _db.Orders.AsNoTracking()
            .Where(o => o.BuyerId == buyerId)
            .OrderByDescending(o => o.CreatedAt)
            .ThenBy(o => o.Id)
            .Select(o => new OrderDto(
                o.Id,
                o.Status.ToString(),
                o.AmountCents,
                o.Currency,
                null,
                o.CreatedAt))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }
}
