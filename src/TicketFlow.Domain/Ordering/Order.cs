namespace TicketFlow.Domain.Ordering;

using TicketFlow.Domain.Common;

public sealed class Order : BaseEntity
{
    public string BuyerId { get; set; } = string.Empty;
    public Guid EventId { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Pending;
    public long AmountCents { get; set; }
    public string Currency { get; set; } = "MAD";
    public string IdempotencyKey { get; set; } = string.Empty;
    public string? PaymentIntentId { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? PaidAt { get; set; }

    public ICollection<OrderItem> Items { get; init; } = [];
}
