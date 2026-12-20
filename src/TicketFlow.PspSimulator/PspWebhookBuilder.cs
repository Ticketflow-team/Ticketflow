namespace TicketFlow.PspSimulator;

using System.Globalization;
using TicketFlow.Infrastructure.Payments;

/// <summary>Scénario de signature produit par le simulateur.</summary>
public enum WebhookMode
{
    /// <summary>Signature HMAC correcte, horodatage courant → doit être accepté (200).</summary>
    Valid,

    /// <summary>Signature calculée avec un mauvais secret (attaquant) → doit être rejeté (401).</summary>
    Forged,

    /// <summary>Signature correcte mais horodatage hors fenêtre 5 min → doit être rejeté (401).</summary>
    Expired,
}

/// <summary>Un webhook simulé : son corps brut et l'en-tête <c>Stripe-Signature</c> associé.</summary>
public sealed record SimulatedWebhook(string Payload, string SignatureHeader);

/// <summary>
/// Cœur (testable) du simulateur PSP (DEV-18). Construit des événements <c>payment_intent.succeeded</c>
/// et les signe selon un scénario. Le mode <see cref="WebhookMode.Valid"/> réutilise le MÊME schéma HMAC
/// que la vérification (<see cref="FakePaymentGateway.Sign"/>) → un webhook valide est accepté, un forgé rejeté.
/// </summary>
public static class PspWebhookBuilder
{
    public static SimulatedWebhook BuildPaymentSucceeded(
        Guid orderId,
        long amountCents,
        string currency,
        string secret,
        WebhookMode mode = WebhookMode.Valid,
        string? eventId = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        ArgumentException.ThrowIfNullOrWhiteSpace(secret);

        var id = eventId ?? $"evt_sim_{Guid.NewGuid():N}";
        var amount = amountCents.ToString(CultureInfo.InvariantCulture);
        var payload =
            $$"""{"id":"{{id}}","type":"payment_intent.succeeded","orderId":"{{orderId}}","amountCents":{{amount}},"currency":"{{currency}}"}""";

        var signature = mode switch
        {
            WebhookMode.Valid => FakePaymentGateway.Sign(payload, secret),
            WebhookMode.Expired => FakePaymentGateway.Sign(payload, secret, DateTimeOffset.UtcNow.AddMinutes(-10)),
            WebhookMode.Forged => FakePaymentGateway.Sign(payload, secret + "_tampered"),
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };

        return new SimulatedWebhook(payload, signature);
    }
}
