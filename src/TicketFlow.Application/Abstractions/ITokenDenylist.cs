namespace TicketFlow.Application.Abstractions;

/// <summary>
/// Denylist des identifiants de jeton (<c>jti</c>) revoques (logout, compromission, rotation).
/// Implementee sur Valkey avec un TTL egal a la duree de vie restante du jeton, de sorte que
/// l'entree disparait d'elle-meme quand le jeton aurait de toute facon expire.
/// Primitive fournie par C (DEV-03) ; consommee par la validation JWT stricte (DEV-08, B).
/// </summary>
public interface ITokenDenylist
{
    /// <summary>Marque un <paramref name="jti"/> comme revoque pendant <paramref name="ttl"/>.</summary>
    Task DenyAsync(string jti, TimeSpan ttl, CancellationToken ct = default);

    /// <summary>Vrai si le <paramref name="jti"/> figure dans la denylist (jeton a rejeter).</summary>
    Task<bool> IsDeniedAsync(string jti, CancellationToken ct = default);
}
