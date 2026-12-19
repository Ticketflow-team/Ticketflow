namespace TicketFlow.Application.Abstractions;

using TicketFlow.Domain.Common;

public interface IPaymentGateway
{
    Task<PaymentIntentResult> CreateIntentAsync(Money amount, Guid orderId, CancellationToken ct = default);
    WebhookVerification VerifyWebhook(string rawPayload, string signatureHeader);
}

public sealed record PaymentIntentResult(string IntentId, string ClientSecret);

public sealed record WebhookVerification(
    bool Valid,
    string? EventId,
    string? Type,
    long AmountCents,
    string Currency,
    Guid? OrderId);
