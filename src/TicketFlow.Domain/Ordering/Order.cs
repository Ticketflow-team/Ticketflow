namespace TicketFlow.Domain.Ordering;

using TicketFlow.Domain.Catalog;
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

    /// <summary>
    /// Recalcule le montant total autoritaire côté serveur à partir des TicketTypes (T01 / T02).
    /// Le client ne dicte jamais le prix.
    /// </summary>
    public Result<Money> RecalculateTotal(IEnumerable<(TicketType Type, int Quantity)> requestedLines)
    {
        ArgumentNullException.ThrowIfNull(requestedLines);

        if (Status != OrderStatus.Pending)
        {
            return Result.Fail<Money>("ORDER_NOT_PENDING", "Cannot modify items on a non-pending order.");
        }

        Items.Clear();
        Money? total = null;

        foreach (var (ticketType, qty) in requestedLines)
        {
            if (qty <= 0)
            {
                return Result.Fail<Money>("INVALID_QUANTITY", "Order item quantity must be positive.");
            }

            if (ticketType.EventId != EventId)
            {
                return Result.Fail<Money>("EVENT_MISMATCH", "TicketType does not belong to this order's event.");
            }

            var lineTotal = ticketType.UnitPrice.Multiply(qty);
            total = total is null ? lineTotal : total.Value.Add(lineTotal);

            Items.Add(new OrderItem
            {
                OrderId = Id,
                TicketTypeId = ticketType.Id,
                Quantity = qty,
                UnitPriceCents = ticketType.PriceCents
            });
        }

        if (total is null || total.Value.Cents <= 0)
        {
            return Result.Fail<Money>("EMPTY_ORDER", "Order must contain at least one item.");
        }

        AmountCents = total.Value.Cents;
        Currency = total.Value.Currency;
        return Result.Ok(total.Value);
    }

    public Result AttachPaymentIntent(string paymentIntentId)
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Fail("ORDER_NOT_PENDING", "PaymentIntent can only be attached to a Pending order.");
        }

        if (string.IsNullOrWhiteSpace(paymentIntentId))
        {
            return Result.Fail("INVALID_INTENT", "PaymentIntentId cannot be empty.");
        }

        PaymentIntentId = paymentIntentId;
        return Result.Ok();
    }

    /// <summary>
    /// Transition Pending -> Paid avec réconciliation stricte du montant et de la devise (T03 / T04).
    /// </summary>
    public Result MarkAsPaid(long webhookAmountCents, string webhookCurrency, DateTimeOffset paidAt)
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Fail("INVALID_TRANSITION", $"Cannot mark order as Paid from state {Status}.");
        }

        if (webhookAmountCents != AmountCents ||
            !string.Equals(webhookCurrency, Currency, StringComparison.OrdinalIgnoreCase))
        {
            return Result.Fail("AMOUNT_MISMATCH", "Webhook payment amount or currency does not match order total.");
        }

        Status = OrderStatus.Paid;
        PaidAt = paidAt;
        return Result.Ok();
    }

    public Result Cancel()
    {
        if (Status != OrderStatus.Pending)
        {
            return Result.Fail("INVALID_TRANSITION", $"Cannot cancel order in state {Status}.");
        }

        Status = OrderStatus.Cancelled;
        return Result.Ok();
    }

    public Result Refund()
    {
        if (Status != OrderStatus.Paid)
        {
            return Result.Fail("INVALID_TRANSITION", $"Only Paid orders can be refunded (current: {Status}).");
        }

        Status = OrderStatus.Refunded;
        return Result.Ok();
    }
}
