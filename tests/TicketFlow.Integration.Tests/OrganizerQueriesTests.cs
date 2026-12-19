namespace TicketFlow.Integration.Tests;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Catalog;

/// <summary>
/// Tests d'intégration DEV-13 (espace organisateur + revenus) contre un vrai PostgreSQL.
/// Chaque test travaille dans une transaction annulée (rollback) → aucune pollution de la base.
/// </summary>
public sealed class OrganizerQueriesTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public OrganizerQueriesTests(PostgresFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task GetOrganizerEvents_IncludesDrafts_AndOnlyMine()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var me = $"org-{Guid.NewGuid():N}";
        var other = $"org-{Guid.NewGuid():N}";
        ctx.Events.AddRange(
            new Event { OrganizerId = me, Title = "Pub", StartsAt = DateTimeOffset.UtcNow.AddDays(10), Status = EventStatus.Published },
            new Event { OrganizerId = me, Title = "Brouillon", StartsAt = DateTimeOffset.UtcNow.AddDays(5), Status = EventStatus.Draft },
            new Event { OrganizerId = other, Title = "Autre orga", StartsAt = DateTimeOffset.UtcNow.AddDays(7), Status = EventStatus.Published });
        await ctx.SaveChangesAsync();

        var events = await new OrganizerQueries(ctx).GetOrganizerEventsAsync(me);

        // Mes 2 événements (brouillon inclus), ceux des autres exclus.
        Assert.Equal(2, events.Count);
        Assert.All(events, e => Assert.Equal(me, e.OrganizerId));
        Assert.Contains(events, e => e.Status == "Draft");

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task GetOrganizerRevenue_CountsOnlyPaidOrders_WithPerEventBreakdown()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var me = $"org-{Guid.NewGuid():N}";
        var other = $"org-{Guid.NewGuid():N}";

        var ev = new Event { OrganizerId = me, Title = "Concert", StartsAt = DateTimeOffset.UtcNow.AddDays(12), Status = EventStatus.Published };
        var tt = new TicketType { Name = "GA", PriceCents = 2500, Currency = "MAD", Quantity = 100, SoldCount = 0 };
        ev.TicketTypes.Add(tt);
        var evOther = new Event { OrganizerId = other, Title = "Pas à moi", StartsAt = DateTimeOffset.UtcNow.AddDays(9), Status = EventStatus.Published };
        ctx.Events.AddRange(ev, evOther);
        await ctx.SaveChangesAsync();

        // Commande PAYÉE (compte) : 2 billets, 5000c.
        var paid = NewOrder(ev.Id, OrderStatus.Paid, 5000);
        paid.Items.Add(new OrderItem { TicketTypeId = tt.Id, Quantity = 2, UnitPriceCents = 2500 });
        // Commande EN ATTENTE (ne compte pas).
        var pending = NewOrder(ev.Id, OrderStatus.Pending, 2500);
        pending.Items.Add(new OrderItem { TicketTypeId = tt.Id, Quantity = 1, UnitPriceCents = 2500 });
        // Commande payée d'un AUTRE organisateur (ne compte pas pour moi).
        var otherPaid = NewOrder(evOther.Id, OrderStatus.Paid, 9999);
        ctx.Orders.AddRange(paid, pending, otherPaid);
        await ctx.SaveChangesAsync();

        var revenue = await new OrganizerQueries(ctx).GetOrganizerRevenueAsync(me);

        Assert.Equal(5000, revenue.TotalRevenueCents); // seule la commande payée, la mienne
        Assert.Equal(1, revenue.PaidOrders);           // Pending et autre-orga exclus
        Assert.Equal(2, revenue.TicketsSold);          // 2 billets payés
        Assert.Equal("MAD", revenue.Currency);

        var evRevenue = Assert.Single(revenue.ByEvent, x => x.EventId == ev.Id);
        Assert.Equal(5000, evRevenue.RevenueCents);
        Assert.Equal(2, evRevenue.TicketsSold);

        await tx.RollbackAsync();
    }

    private static Order NewOrder(Guid eventId, OrderStatus status, long amountCents) => new()
    {
        BuyerId = $"buyer-{Guid.NewGuid():N}",
        EventId = eventId,
        Status = status,
        AmountCents = amountCents,
        Currency = "MAD",
        IdempotencyKey = Guid.NewGuid().ToString("N"),
        CreatedAt = DateTimeOffset.UtcNow,
        PaidAt = status == OrderStatus.Paid ? DateTimeOffset.UtcNow : null,
    };
}
