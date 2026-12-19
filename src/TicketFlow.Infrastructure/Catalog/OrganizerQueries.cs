namespace TicketFlow.Infrastructure.Catalog;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Catalog;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Ordering;

/// <summary>
/// Adaptateur EF Core de <see cref="IOrganizerQueries"/> (DEV-13 / UC7). Lecture seule, AsNoTracking,
/// projection en DTO. Les revenus sont agrégés en base à partir des seules commandes <c>Paid</c>
/// (T11 : intégrité financière, montant autoritaire serveur).
/// </summary>
public sealed class OrganizerQueries : IOrganizerQueries
{
    // MVP mono-devise (le domaine est centré MAD). Repris tel quel si aucune commande.
    private const string DefaultCurrency = "MAD";

    private readonly IAppDbContext _db;

    public OrganizerQueries(IAppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<EventDto>> GetOrganizerEventsAsync(
        string organizerId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(organizerId);

        return await _db.Events.AsNoTracking()
            .Where(e => e.OrganizerId == organizerId)
            .OrderByDescending(e => e.StartsAt)
            .ThenBy(e => e.Id)
            .Select(e => new EventDto(
                e.Id,
                e.OrganizerId,
                e.Title,
                e.StartsAt,
                e.Status.ToString(),
                e.TicketTypes
                    .OrderBy(t => t.PriceCents)
                    .Select(t => new TicketTypeDto(
                        t.Id,
                        t.Name,
                        t.PriceCents,
                        t.Currency,
                        t.Quantity - t.SoldCount < 0 ? 0 : t.Quantity - t.SoldCount))
                    .ToList()))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<RevenueDto> GetOrganizerRevenueAsync(
        string organizerId, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(organizerId);

        // 1) Les événements de l'organisateur (id + libellé + statut).
        var myEvents = await _db.Events.AsNoTracking()
            .Where(e => e.OrganizerId == organizerId)
            .Select(e => new EventHeader(e.Id, e.Title, e.Status.ToString()))
            .ToListAsync(ct)
            .ConfigureAwait(false);

        if (myEvents.Count == 0)
        {
            return new RevenueDto(0, DefaultCurrency, 0, 0, []);
        }

        var eventIds = myEvents.Select(e => e.Id).ToList();

        // 2) Revenu + nb de commandes PAYÉES, agrégés en base par événement.
        var revenueByEvent = (await _db.Orders.AsNoTracking()
            .Where(o => o.Status == OrderStatus.Paid && eventIds.Contains(o.EventId))
            .GroupBy(o => o.EventId)
            .Select(g => new { EventId = g.Key, Revenue = g.Sum(o => o.AmountCents), Orders = g.Count() })
            .ToListAsync(ct)
            .ConfigureAwait(false))
            .ToDictionary(x => x.EventId);

        // 3) Billets vendus (items des commandes payées), agrégés en base par événement.
        var ticketsByEvent = (await (
                from oi in _db.OrderItems.AsNoTracking()
                join o in _db.Orders.AsNoTracking() on oi.OrderId equals o.Id
                where o.Status == OrderStatus.Paid && eventIds.Contains(o.EventId)
                group oi by o.EventId into g
                select new { EventId = g.Key, Tickets = g.Sum(x => x.Quantity) })
            .ToListAsync(ct)
            .ConfigureAwait(false))
            .ToDictionary(x => x.EventId);

        var byEvent = myEvents
            .Select(e =>
            {
                var revenue = revenueByEvent.GetValueOrDefault(e.Id);
                var tickets = ticketsByEvent.GetValueOrDefault(e.Id);
                return new EventRevenueDto(
                    e.Id,
                    e.Title,
                    e.Status,
                    revenue?.Revenue ?? 0,
                    revenue?.Orders ?? 0,
                    tickets?.Tickets ?? 0);
            })
            .OrderByDescending(x => x.RevenueCents)
            .ThenBy(x => x.EventId)
            .ToList();

        return new RevenueDto(
            byEvent.Sum(x => x.RevenueCents),
            DefaultCurrency,
            byEvent.Sum(x => x.PaidOrders),
            byEvent.Sum(x => x.TicketsSold),
            byEvent);
    }

    private sealed record EventHeader(Guid Id, string Title, string Status);
}
