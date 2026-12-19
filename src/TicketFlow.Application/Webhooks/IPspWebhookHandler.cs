namespace TicketFlow.Application.Webhooks;

using TicketFlow.Domain.Common;

/// <summary>
/// Traite un webhook PSP brut (DEV-17 / UC4, T03·T04). Vérifie la signature, déduplique par
/// identifiant d'événement, et réconcilie le paiement (montant/devise) de façon <b>fail-closed</b>.
/// </summary>
public interface IPspWebhookHandler
{
    /// <returns>
    /// <c>Ok</c> si l'événement est authentique et traité (ou ignoré car déjà vu) ;
    /// <c>Fail("INVALID_SIGNATURE")</c> si la signature est invalide (→ 401).
    /// </returns>
    Task<Result> HandleAsync(string rawPayload, string signatureHeader, CancellationToken ct = default);
}
