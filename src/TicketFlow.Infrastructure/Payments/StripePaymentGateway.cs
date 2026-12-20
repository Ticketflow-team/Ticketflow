namespace TicketFlow.Infrastructure.Payments;

using Stripe;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Common;

/// <summary>
/// Passerelle Stripe réelle (DEV-16/17). Crée un PaymentIntent idempotent (clé passée à Stripe) et
/// vérifie les webhooks via <see cref="EventUtility.ConstructEvent(string, string, string, long, bool)"/>
/// (HMAC temps constant + fenêtre 5 min). Clés injectées (jamais en dur, jamais commitées).
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway
{
    private const string PaymentSucceeded = "payment_intent.succeeded";

    private readonly string _secretKey;
    private readonly string? _webhookSecret;

    public StripePaymentGateway(string secretKey, string? webhookSecret)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretKey);
        _secretKey = secretKey;
        _webhookSecret = webhookSecret;
    }

    public async Task<Result<PaymentIntentResult>> CreatePaymentIntentAsync(
        long amountCents,
        string currency,
        Guid orderId,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        var options = new PaymentIntentCreateOptions
        {
            Amount = amountCents,
            Currency = currency, // code ISO-4217 ; Stripe normalise la casse côté serveur
            Metadata = new Dictionary<string, string> { ["order_id"] = orderId.ToString() },
            AutomaticPaymentMethods = new PaymentIntentAutomaticPaymentMethodsOptions { Enabled = true },
        };

        // Clé et idempotence passées par requête (pas d'état global muté) → thread-safe.
        var requestOptions = new RequestOptions { ApiKey = _secretKey, IdempotencyKey = idempotencyKey };

        try
        {
            var intent = await new PaymentIntentService()
                .CreateAsync(options, requestOptions, ct)
                .ConfigureAwait(false);

            if (string.IsNullOrWhiteSpace(intent.ClientSecret))
            {
                return Result.Fail<PaymentIntentResult>("PAYMENT_GATEWAY_ERROR", "Stripe did not return a client secret.");
            }

            return Result.Ok(new PaymentIntentResult(intent.Id, intent.ClientSecret));
        }
        catch (StripeException ex)
        {
            return Result.Fail<PaymentIntentResult>(
                "PAYMENT_GATEWAY_ERROR",
                $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
    }

    public async Task<Result<RefundResult>> RefundAsync(
        string paymentIntentId,
        long amountCents,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return Result.Fail<RefundResult>("PAYMENT_GATEWAY_ERROR", "Aucun PaymentIntent rattaché à la commande.");
        }

        var options = new RefundCreateOptions
        {
            PaymentIntent = paymentIntentId,
            Amount = amountCents, // remboursement intégral du montant calculé serveur
        };

        // Clé et idempotence passées par requête (pas d'état global muté) → thread-safe + anti-double-remboursement.
        var requestOptions = new RequestOptions { ApiKey = _secretKey, IdempotencyKey = idempotencyKey };

        try
        {
            var refund = await new RefundService()
                .CreateAsync(options, requestOptions, ct)
                .ConfigureAwait(false);

            return Result.Ok(new RefundResult(refund.Id, refund.Status));
        }
        catch (StripeException ex)
        {
            return Result.Fail<RefundResult>(
                "PAYMENT_GATEWAY_ERROR",
                $"Stripe error: {ex.StripeError?.Message ?? ex.Message}");
        }
    }

    public WebhookVerification VerifyWebhook(string rawPayload, string signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(_webhookSecret))
        {
            return Invalid;
        }

        try
        {
            // ConstructEvent vérifie la signature HMAC + la fenêtre (300 s par défaut) et lève si invalide.
            // throwOnApiVersionMismatch:false → un vrai webhook dont la version API diffère reste accepté.
            var evt = EventUtility.ConstructEvent(rawPayload, signatureHeader, _webhookSecret, throwOnApiVersionMismatch: false);

            if (evt.Type == PaymentSucceeded && evt.Data.Object is PaymentIntent intent)
            {
                intent.Metadata.TryGetValue("order_id", out var orderIdRaw);
                var orderId = Guid.TryParse(orderIdRaw, out var parsed) ? parsed : (Guid?)null;
                return new WebhookVerification(true, evt.Id, evt.Type, intent.Amount, intent.Currency, orderId);
            }

            return new WebhookVerification(true, evt.Id, evt.Type, 0, string.Empty, null);
        }
        catch (StripeException)
        {
            // Signature invalide, payload malformé, ou timestamp hors tolérance.
            return Invalid;
        }
    }

    private static WebhookVerification Invalid => new(false, null, null, 0, string.Empty, null);
}
