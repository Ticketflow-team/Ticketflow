namespace TicketFlow.Application.Abstractions;

/// <summary>
/// Limiteur de debit a fenetre fixe, backe par Valkey (compteur atomique + TTL par fenetre).
/// Primitive fournie par C (DEV-03). Le middleware ASP.NET Core qui l'applique par IP / par
/// compte (fenetre glissante, lockout) reste la responsabilite de B (DEV-10).
/// </summary>
public interface IRateLimiter
{
    /// <summary>
    /// Comptabilise une requete pour <paramref name="key"/> dans la fenetre courante et indique
    /// si elle reste sous la limite <paramref name="permitLimit"/>.
    /// </summary>
    Task<RateLimitResult> TryAcquireAsync(string key, int permitLimit, TimeSpan window, CancellationToken ct = default);
}

/// <summary>
/// Resultat d'une tentative : <see cref="Allowed"/> faux = quota depasse (a traduire en 429 par l'appelant).
/// </summary>
public readonly record struct RateLimitResult(bool Allowed, long Count, int Limit, TimeSpan Window);
