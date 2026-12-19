namespace TicketFlow.Application.Catalog;

using TicketFlow.Application.Contracts;

/// <summary>
/// Requêtes de l'espace organisateur (UC7 / DEV-13, owner A).
/// L'identité de l'organisateur est TOUJOURS dérivée du jeton côté serveur (jamais d'un paramètre
/// client) : chaque méthode est scoppée à <paramref name="organizerId"/> → anti-BFLA / anti-BOLA.
/// Ne renvoie que des DTO.
/// </summary>
public interface IOrganizerQueries
{
    /// <summary>Tous les événements de l'organisateur, TOUS statuts inclus (brouillons compris).</summary>
    Task<IReadOnlyList<EventDto>> GetOrganizerEventsAsync(string organizerId, CancellationToken ct = default);

    /// <summary>Revenus agrégés de l'organisateur (commandes Paid uniquement) + détail par événement.</summary>
    Task<RevenueDto> GetOrganizerRevenueAsync(string organizerId, CancellationToken ct = default);
}
