namespace TicketFlow.Application.Abstractions;

using TicketFlow.Domain.Common;

/// <summary>Résultat de création d'un PaymentIntent : l'identifiant (persisté) et le clientSecret (éphémère).</summary>
public sealed record PaymentIntentResult(string PaymentIntentId, string ClientSecret);

/// <summary>
/// Résultat de vérification d'un webhook PSP (DEV-17). <paramref name="Valid"/> = signature HMAC + fenêtre
/// temporelle OK. Les autres champs ne sont renseignés que si <paramref name="Valid"/> est vrai.
/// </summary>
public sealed record WebhookVerification(
    bool Valid,
    string? EventId,
    string? Type,
    long AmountCents,
    string Currency,
    Guid? OrderId);

/// <summary>Résultat d'un remboursement PSP (DEV-21) : l'identifiant du remboursement et son statut.</summary>
public sealed record RefundResult(string RefundId, string Status);

/// <summary>
/// Port unique vers le PSP (UC4). Deux responsabilités :
/// <list type="bullet">
///   <item>créer un PaymentIntent idempotent pour un montant <b>calculé serveur</b> (DEV-16) ;</item>
///   <item>vérifier l'authenticité d'un webhook entrant (HMAC temps constant + fenêtre, DEV-17) ;</item>
///   <item>émettre un remboursement idempotent déclenché par le back-office (DEV-21 / UC8).</item>
/// </list>
/// Implémentations : <c>StripePaymentGateway</c> (réelle) et <c>FakePaymentGateway</c> (dev/CI/tests).
/// </summary>
public interface IPaymentGateway
{
    Task<Result<PaymentIntentResult>> CreatePaymentIntentAsync(
        long amountCents,
        string currency,
        Guid orderId,
        string idempotencyKey,
        CancellationToken ct = default);

    /// <summary>Vérifie la signature d'un webhook brut. Ne lève jamais : renvoie <c>Valid=false</c> si invalide.</summary>
    WebhookVerification VerifyWebhook(string rawPayload, string signatureHeader);

    /// <summary>
    /// Rembourse (intégralement) le paiement rattaché à une commande (DEV-21 / UC8). L'<paramref name="idempotencyKey"/>
    /// est propagée au PSP pour qu'un rejeu ne crée jamais un second remboursement. Ne lève pas : renvoie un
    /// <see cref="Result"/> en échec (code <c>PAYMENT_GATEWAY_ERROR</c>) si le PSP refuse — l'appelant reste fail-closed.
    /// </summary>
    Task<Result<RefundResult>> RefundAsync(
        string paymentIntentId,
        long amountCents,
        string idempotencyKey,
        CancellationToken ct = default);
}
