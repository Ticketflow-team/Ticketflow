namespace TicketFlow.Application.Ordering;

using TicketFlow.Domain.Common;

/// <summary>Résultat de création d'un PaymentIntent : l'identifiant (persisté) et le clientSecret (éphémère).</summary>
public sealed record PaymentIntentResult(string PaymentIntentId, string ClientSecret);

/// <summary>
/// Port vers la passerelle de paiement (UC4 / DEV-16). Crée un intention de paiement idempotente
/// pour un montant <b>déjà calculé serveur</b> et renvoie le clientSecret à transmettre au client.
/// </summary>
public interface IPaymentGateway
{
    Task<Result<PaymentIntentResult>> CreatePaymentIntentAsync(
        long amountCents,
        string currency,
        Guid orderId,
        string idempotencyKey,
        CancellationToken ct = default);
}
