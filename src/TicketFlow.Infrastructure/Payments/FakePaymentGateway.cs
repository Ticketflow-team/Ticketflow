namespace TicketFlow.Infrastructure.Payments;

using TicketFlow.Application.Ordering;
using TicketFlow.Domain.Common;

/// <summary>
/// Passerelle de paiement factice (DEV-16) — utilisée en dev/CI/tests quand aucune clé Stripe n'est
/// configurée. Déterministe, aucun appel réseau, aucun secret. Permet de valider tout le flux
/// (PaymentIntent + clientSecret) sans dépendre de Stripe.
/// </summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    public Task<Result<PaymentIntentResult>> CreatePaymentIntentAsync(
        long amountCents,
        string currency,
        Guid orderId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var intentId = $"pi_fake_{orderId:N}";
        var clientSecret = $"{intentId}_secret_{idempotencyKey}";
        return Task.FromResult(Result.Ok(new PaymentIntentResult(intentId, clientSecret)));
    }
}
