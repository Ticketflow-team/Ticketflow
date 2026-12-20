namespace TicketFlow.Infrastructure.Payments;

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Common;

/// <summary>
/// Passerelle factice (DEV-16/17) — dev/CI/tests sans clé Stripe. Déterministe, aucun appel réseau.
/// Elle reproduit le <b>schéma de signature de Stripe</b> (<c>t=&lt;unix&gt;,v1=&lt;hmac&gt;</c>) afin que
/// le simulateur PSP (DEV-18) et les tests puissent forger des webhooks valides ou invalides vérifiés
/// par la même logique (HMAC-SHA256 temps constant + fenêtre 5 min).
/// </summary>
public sealed class FakePaymentGateway : IPaymentGateway
{
    private const string DefaultDevWebhookSecret = "whsec_fake_dev_secret";
    private const long ToleranceSeconds = 300; // fenêtre 5 min (comme Stripe)

    private static readonly JsonSerializerOptions JsonOptions = new() { PropertyNameCaseInsensitive = true };

    private readonly string _webhookSecret;

    public FakePaymentGateway(string? webhookSecret = null)
    {
        _webhookSecret = string.IsNullOrWhiteSpace(webhookSecret) ? DefaultDevWebhookSecret : webhookSecret;
    }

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

    public Task<Result<RefundResult>> RefundAsync(
        string paymentIntentId,
        long amountCents,
        string idempotencyKey,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return Task.FromResult(
                Result.Fail<RefundResult>("PAYMENT_GATEWAY_ERROR", "Aucun PaymentIntent rattaché à la commande."));
        }

        // Déterministe : dérivé du PaymentIntent (préfixe Stripe « re_ »), aucun appel réseau.
        var refundId = $"re_fake_{paymentIntentId}";
        return Task.FromResult(Result.Ok(new RefundResult(refundId, "succeeded")));
    }

    public WebhookVerification VerifyWebhook(string rawPayload, string signatureHeader)
    {
        if (!IsSignatureValid(rawPayload, signatureHeader))
        {
            return Invalid;
        }

        FakeWebhookPayload? payload;
        try
        {
            payload = JsonSerializer.Deserialize<FakeWebhookPayload>(rawPayload, JsonOptions);
        }
        catch (JsonException)
        {
            return Invalid;
        }

        if (payload is null || string.IsNullOrEmpty(payload.Id))
        {
            return Invalid;
        }

        return new WebhookVerification(
            true,
            payload.Id,
            payload.Type,
            payload.AmountCents,
            payload.Currency ?? string.Empty,
            payload.OrderId);
    }

    /// <summary>
    /// Signe un payload avec le schéma Stripe (<c>t=&lt;unix&gt;,v1=&lt;hmac&gt;</c>). Utilisé par les tests
    /// et le simulateur PSP pour produire un en-tête de signature valide.
    /// </summary>
    public static string Sign(string payload, string secret, DateTimeOffset? at = null)
    {
        ArgumentNullException.ThrowIfNull(payload);
        var timestamp = (at ?? DateTimeOffset.UtcNow).ToUnixTimeSeconds();
        var signature = ComputeHmac(secret, $"{timestamp}.{payload}");
        return $"t={timestamp.ToString(CultureInfo.InvariantCulture)},v1={signature}";
    }

    private bool IsSignatureValid(string payload, string signatureHeader)
    {
        if (string.IsNullOrWhiteSpace(signatureHeader))
        {
            return false;
        }

        long? timestamp = null;
        string? provided = null;
        foreach (var part in signatureHeader.Split(','))
        {
            var kv = part.Split('=', 2);
            if (kv.Length != 2)
            {
                continue;
            }

            if (kv[0] == "t" && long.TryParse(kv[1], NumberStyles.Integer, CultureInfo.InvariantCulture, out var ts))
            {
                timestamp = ts;
            }
            else if (kv[0] == "v1")
            {
                provided = kv[1];
            }
        }

        if (timestamp is null || string.IsNullOrEmpty(provided))
        {
            return false;
        }

        // Fenêtre temporelle (anti-rejeu d'anciennes signatures).
        if (Math.Abs(DateTimeOffset.UtcNow.ToUnixTimeSeconds() - timestamp.Value) > ToleranceSeconds)
        {
            return false;
        }

        var expected = ComputeHmac(_webhookSecret, $"{timestamp.Value.ToString(CultureInfo.InvariantCulture)}.{payload}");

        // Comparaison à temps constant (anti timing-attack).
        return CryptographicOperations.FixedTimeEquals(
            Encoding.UTF8.GetBytes(expected),
            Encoding.UTF8.GetBytes(provided));
    }

    private static string ComputeHmac(string secret, string data)
    {
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
        var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
        return Convert.ToHexStringLower(hash);
    }

    private static WebhookVerification Invalid => new(false, null, null, 0, string.Empty, null);

    private sealed record FakeWebhookPayload(string Id, string Type, Guid? OrderId, long AmountCents, string? Currency);
}
