namespace TicketFlow.Application.Identity;

using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;

/// <summary>
/// Profil client détaillé (« Mon compte »). Toutes les opérations sont scopées au
/// <paramref name="userId"/> du jeton (anti-BOLA T05/T09) : un client ne lit/écrit que le sien.
/// </summary>
public interface ICustomerProfileService
{
    /// <summary>Profil de l'utilisateur, ou un profil par défaut non persisté s'il n'existe pas encore.</summary>
    Task<ProfileDetailsDto> GetAsync(string userId, CancellationToken ct = default);

    /// <summary>Crée ou met à jour (upsert) le profil de l'utilisateur après validation serveur.</summary>
    Task<Result<ProfileDetailsDto>> UpdateAsync(string userId, UpdateProfileDto update, CancellationToken ct = default);
}
