namespace TicketFlow.Domain.Identity;

using TicketFlow.Domain.Common;

/// <summary>
/// Profil client détaillé, souverain et local (découplé de Keycloak). Un enregistrement par
/// utilisateur, identifié par <see cref="UserId"/> (le <c>sub</c> du jeton OIDC). Ne contient
/// aucun secret (ni mot de passe, ni moyen de paiement) — uniquement des informations de profil
/// que le client édite lui-même.
/// </summary>
public sealed class CustomerProfile : BaseEntity
{
    /// <summary>Identifiant stable de l'utilisateur Keycloak (claim <c>sub</c>).</summary>
    public string UserId { get; set; } = string.Empty;

    /// <summary>Nom affiché choisi par le client (peut compléter/écraser le nom du jeton).</summary>
    public string DisplayName { get; set; } = string.Empty;

    public string? Phone { get; set; }

    public string? City { get; set; }

    /// <summary>Code pays ISO-3166-1 alpha-2 (ex. « MA »).</summary>
    public string? Country { get; set; }

    /// <summary>Langue préférée (« fr », « en » ou « ar »).</summary>
    public string PreferredLanguage { get; set; } = "fr";

    public bool MarketingEmailsOptIn { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset UpdatedAt { get; set; }
}
