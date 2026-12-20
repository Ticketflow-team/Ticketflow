namespace TicketFlow.Application.Abstractions;

/// <summary>
/// Résultat de vérification du journal d'audit chaîné (DEV-22). <paramref name="Valid"/> est vrai si la chaîne
/// entière est intacte. En cas de rupture, <paramref name="BrokenAtSeq"/> et <paramref name="Reason"/>
/// localisent la première incohérence (<c>HASH_MISMATCH</c> ou <c>PREV_HASH_MISMATCH</c>).
/// </summary>
public sealed record AuditChainVerification(
    bool Valid,
    long EntriesChecked,
    long? BrokenAtSeq,
    string? Reason);

/// <summary>Vérifie l'intégrité du journal d'audit en recalculant toute la chaîne de hash (UC8 — « chaîne vérifiable »).</summary>
public interface IAuditChainVerifier
{
    Task<AuditChainVerification> VerifyAsync(CancellationToken ct = default);
}
