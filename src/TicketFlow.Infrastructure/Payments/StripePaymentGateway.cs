namespace TicketFlow.Infrastructure.Payments;

using Stripe;
using TicketFlow.Application.Ordering;
using TicketFlow.Domain.Common;

/// <summary>
/// Passerelle Stripe réelle (DEV-16 / UC4). Crée un PaymentIntent idempotent (clé passée à Stripe)
/// pour un montant calculé serveur, et renvoie son clientSecret. La clé secrète est injectée
/// (jamais en dur, jamais commitée). Les erreurs Stripe sont converties en <see cref="Result"/>.
/// </summary>
public sealed class StripePaymentGateway : IPaymentGateway
{
    private readonly string _secretKey;

    public StripePaymentGateway(string secretKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(secretKey);
        _secretKey = secretKey;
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
}
