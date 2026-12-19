namespace TicketFlow.Infrastructure.Catalog;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Catalog;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Catalog;

/// <summary>
/// Adaptateur EF Core de <see cref="ICatalogQueries"/> (DEV-12 / UC2). Vit dans Infrastructure
/// (accès données + traductions Npgsql) ; l'interface reste dans Application.
/// Requêtes paramétrées, AsNoTracking, projection en DTO (jamais d'entité EF renvoyée).
/// Règle de visibilité publique : seuls les événements <see cref="EventStatus.Published"/> sont exposés
/// (brouillons/annulés/terminés ne fuitent pas → anti-énumération).
/// </summary>
public sealed class CatalogQueries : ICatalogQueries
{
    private const int MaxPageSize = 50;
    private readonly IAppDbContext _db;

    public CatalogQueries(IAppDbContext db)
    {
        ArgumentNullException.ThrowIfNull(db);
        _db = db;
    }

    public async Task<IReadOnlyList<EventSummaryDto>> SearchPublishedEventsAsync(
        string? query, int page, int pageSize, CancellationToken ct = default)
    {
        var safePage = page < 1 ? 1 : page;
        var safeSize = pageSize is < 1 or > MaxPageSize ? MaxPageSize : pageSize;

        var events = _db.Events.AsNoTracking()
            .Where(e => e.Status == EventStatus.Published);

        if (!string.IsNullOrWhiteSpace(query))
        {
            // ILIKE paramétré (insensible à la casse) ; les wildcards saisis par l'utilisateur sont
            // échappés pour rester une recherche de sous-chaîne littérale (pas d'injection de motif).
            var pattern = $"%{EscapeLike(query.Trim())}%";
            events = events.Where(e => EF.Functions.ILike(e.Title, pattern, "\\"));
        }

        return await events
            .OrderBy(e => e.StartsAt)
            .ThenBy(e => e.Id)
            .Skip((safePage - 1) * safeSize)
            .Take(safeSize)
            .Select(e => new EventSummaryDto(e.Id, e.Title, e.StartsAt, e.Status.ToString()))
            .ToListAsync(ct)
            .ConfigureAwait(false);
    }

    public async Task<EventDto?> GetPublicEventAsync(Guid id, CancellationToken ct = default)
    {
        return await _db.Events.AsNoTracking()
            .Where(e => e.Id == id && e.Status == EventStatus.Published)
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
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
    }

    private static string EscapeLike(string input) =>
        input.Replace("\\", "\\\\", StringComparison.Ordinal)
             .Replace("%", "\\%", StringComparison.Ordinal)
             .Replace("_", "\\_", StringComparison.Ordinal);
}
