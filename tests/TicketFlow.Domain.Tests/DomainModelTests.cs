using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;
using Xunit;

namespace TicketFlow.Domain.Tests;

public class DomainModelTests
{
    [Fact]
    public void T02_OrderRecalculatesTotalServerSide_AndIgnoresClientPrice()
    {
        var ev = new Event { Title = "Gnawa Festival" };
        var vip = new TicketType { EventId = ev.Id, Name = "VIP", PriceCents = 25000, Currency = "MAD", Quantity = 100 };
        var std = new TicketType { EventId = ev.Id, Name = "Standard", PriceCents = 10000, Currency = "MAD", Quantity = 500 };

        var order = new Order
        {
            BuyerId = "user-123",
            EventId = ev.Id,
            IdempotencyKey = "idem-001",
            CreatedAt = DateTimeOffset.UtcNow
        };

        var result = order.RecalculateTotal([(vip, 2), (std, 3)]);

        Assert.True(result.IsSuccess);
        Assert.Equal(80000, order.AmountCents);
        Assert.Equal("MAD", order.Currency);
        Assert.Equal(2, order.Items.Count);
    }

    [Fact]
    public void Order_StateMachine_EnforcesValidTransitionsAndReconciliation()
    {
        var ev = new Event { Title = "Jazzablanca" };
        var tt = new TicketType { EventId = ev.Id, Name = "Pass", PriceCents = 15000, Currency = "MAD", Quantity = 50 };
        var order = new Order { BuyerId = "buyer-1", EventId = ev.Id, IdempotencyKey = "idem-002" };
        order.RecalculateTotal([(tt, 1)]);

        // Cannot refund while Pending
        Assert.True(order.Refund().IsFailure);

        // Fail-closed if webhook amount does not match server order amount (T03/T04)
        var mismatch = order.MarkAsPaid(100, "MAD", DateTimeOffset.UtcNow);
        Assert.True(mismatch.IsFailure);
        Assert.Equal("AMOUNT_MISMATCH", mismatch.ErrorCode);
        Assert.Equal(OrderStatus.Pending, order.Status);

        // Valid transition Pending -> Paid
        var paid = order.MarkAsPaid(15000, "MAD", DateTimeOffset.UtcNow);
        Assert.True(paid.IsSuccess);
        Assert.Equal(OrderStatus.Paid, order.Status);

        // Cannot cancel once Paid, can Refund
        Assert.True(order.Cancel().IsFailure);
        Assert.True(order.Refund().IsSuccess);
        Assert.Equal(OrderStatus.Refunded, order.Status);
    }

    [Fact]
    public void T07_TicketType_ReservePreventsOverselling()
    {
        var tt = new TicketType { EventId = Guid.CreateVersion7(), Name = "Early Bird", PriceCents = 5000, Quantity = 5 };

        Assert.True(tt.Reserve(3).IsSuccess);
        Assert.Equal(2, tt.AvailableQuantity);

        var oversell = tt.Reserve(3);
        Assert.True(oversell.IsFailure);
        Assert.Equal("INSUFFICIENT_INVENTORY", oversell.ErrorCode);
        Assert.Equal(3, tt.SoldCount);
    }

    [Fact]
    public void T25_Ticket_MarkUsedPreventsDoubleScan()
    {
        var ticket = new Ticket { OrderId = Guid.CreateVersion7(), OwnerId = "buyer-1", SigningKeyId = "k1" };

        Assert.True(ticket.MarkUsed().IsSuccess);
        Assert.Equal(TicketStatus.Used, ticket.Status);

        var doubleScan = ticket.MarkUsed();
        Assert.True(doubleScan.IsFailure);
        Assert.Equal("TICKET_ALREADY_USED", doubleScan.ErrorCode);
    }

    [Fact]
    public void Event_PublishAndCancel_EnforcesStateMachine()
    {
        var ev = new Event { Title = "Timitar" };
        Assert.True(ev.Publish().IsSuccess);
        Assert.Equal(EventStatus.Published, ev.Status);
        Assert.True(ev.Publish().IsFailure);

        Assert.True(ev.Cancel().IsSuccess);
        Assert.Equal(EventStatus.Cancelled, ev.Status);
        Assert.True(ev.Cancel().IsFailure);
    }
}
