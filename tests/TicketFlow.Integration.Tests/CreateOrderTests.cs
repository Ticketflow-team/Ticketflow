namespace TicketFlow.Integration.Tests;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Application.Ordering;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Payments;

/// <summary>
/// Tests d'intégration DEV-14 (création de commande, montant recalculé serveur) contre PostgreSQL.
/// Chaque test travaille dans une transaction annulée (rollback) → aucune pollution de la base.
/// </summary>
public sealed class CreateOrderTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public CreateOrderTests(PostgresFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Order_IgnoresClientAmount()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        // Événement publié avec 2 types de billets à prix CONNUS, fixés serveur.
        var ev = new Event { OrganizerId = "org-1", Title = "Concert", StartsAt = DateTimeOffset.UtcNow.AddDays(10), Status = EventStatus.Published };
        var vip = new TicketType { Name = "VIP", PriceCents = 5000, Currency = "MAD", Quantity = 50, SoldCount = 0 };
        var ga = new TicketType { Name = "GA", PriceCents = 2500, Currency = "MAD", Quantity = 50, SoldCount = 0 };
        ev.TicketTypes.Add(vip);
        ev.TicketTypes.Add(ga);
        ctx.Events.Add(ev);
        await ctx.SaveChangesAsync();

        // Le DTO d'entrée n'a AUCUN champ montant : le client ne peut pas imposer de prix (T01/T02).
        var command = new CreateOrderCommand(
            BuyerId: "buyer-1",
            EventId: ev.Id,
            Items: [new OrderLineDto(ga.Id, 2), new OrderLineDto(vip.Id, 1)],
            IdempotencyKey: Guid.NewGuid().ToString("N"));

        var handler = new CreateOrderHandler(ctx, new TestClock(), new FakePaymentGateway());
        var result = await handler.HandleAsync(command);

        Assert.True(result.IsSuccess, result.Error);
        // Montant = 2×2500 + 1×5000 = 10000, calculé SERVEUR à partir des TicketTypes.
        Assert.Equal(10_000, result.Value!.AmountCents);
        Assert.Equal("MAD", result.Value.Currency);
        Assert.Equal("Pending", result.Value.Status);
        // DEV-16 : un clientSecret est désormais renvoyé (PaymentIntent créé via la passerelle).
        Assert.False(string.IsNullOrWhiteSpace(result.Value.ClientSecret));

        // La commande est bien persistée avec le montant serveur, les 2 lignes et le PaymentIntent.
        var persisted = await ctx.Orders.AsNoTracking().Include(o => o.Items).SingleAsync(o => o.Id == result.Value.Id);
        Assert.Equal(10_000, persisted.AmountCents);
        Assert.Equal(2, persisted.Items.Count);
        Assert.Equal(OrderStatus.Pending, persisted.Status);
        Assert.False(string.IsNullOrWhiteSpace(persisted.PaymentIntentId)); // PaymentIntent attaché (T03/T04)

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Order_Rejects_InsufficientInventory()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var ev = new Event { OrganizerId = "org-1", Title = "Petit", StartsAt = DateTimeOffset.UtcNow.AddDays(5), Status = EventStatus.Published };
        var tt = new TicketType { Name = "GA", PriceCents = 2500, Currency = "MAD", Quantity = 3, SoldCount = 2 }; // 1 dispo
        ev.TicketTypes.Add(tt);
        ctx.Events.Add(ev);
        await ctx.SaveChangesAsync();

        var command = new CreateOrderCommand("buyer-1", ev.Id, [new OrderLineDto(tt.Id, 5)], Guid.NewGuid().ToString("N"));
        var result = await new CreateOrderHandler(ctx, new TestClock(), new FakePaymentGateway()).HandleAsync(command);

        Assert.True(result.IsFailure);
        Assert.Equal("INSUFFICIENT_INVENTORY", result.ErrorCode);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Order_Rejects_DraftEvent()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var ev = new Event { OrganizerId = "org-1", Title = "Brouillon", StartsAt = DateTimeOffset.UtcNow.AddDays(5), Status = EventStatus.Draft };
        var tt = new TicketType { Name = "GA", PriceCents = 2500, Currency = "MAD", Quantity = 50, SoldCount = 0 };
        ev.TicketTypes.Add(tt);
        ctx.Events.Add(ev);
        await ctx.SaveChangesAsync();

        var command = new CreateOrderCommand("buyer-1", ev.Id, [new OrderLineDto(tt.Id, 1)], Guid.NewGuid().ToString("N"));
        var result = await new CreateOrderHandler(ctx, new TestClock(), new FakePaymentGateway()).HandleAsync(command);

        Assert.True(result.IsFailure);
        Assert.Equal("EVENT_NOT_AVAILABLE", result.ErrorCode);

        await tx.RollbackAsync();
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
