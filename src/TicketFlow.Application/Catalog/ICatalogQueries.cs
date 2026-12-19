namespace TicketFlow.Application.Catalog;

using TicketFlow.Application.Contracts;

/// <summary>
/// Requêtes de catalogue public (UC2 / DEV-12, owner A).
/// Ne renvoie que des DTO (jamais d'entité EF) et uniquement des événements publiquement visibles.
/// </summary>
public interface ICatalogQueries
{
    /// <summary>Recherche paginée des événements publiés (filtre titre optionnel).</summary>
    Task<IReadOnlyList<EventSummaryDto>> SearchPublishedEventsAsync(
        string? query, int page, int pageSize, CancellationToken ct = default);

    /// <summary>Détail public d'un événement publié (avec ses types de billets), ou null si introuvable/non public.</summary>
    Task<EventDto?> GetPublicEventAsync(Guid id, CancellationToken ct = default);
}
