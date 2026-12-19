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

/// <summary>
/// Port unique vers le PSP (UC4). Deux responsabilités :
/// <list type="bullet">
///   <item>créer un PaymentIntent idempotent pour un montant <b>calculé serveur</b> (DEV-16) ;</item>
///   <item>vérifier l'authenticité d'un webhook entrant (HMAC temps constant + fenêtre, DEV-17).</item>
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
}
