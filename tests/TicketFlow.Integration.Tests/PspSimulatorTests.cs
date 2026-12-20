namespace TicketFlow.Integration.Tests;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Webhooks;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Persistence;
using TicketFlow.PspSimulator;

/// <summary>
/// Tests d'intégration DEV-18 : le simulateur PSP produit des webhooks (valides, forgés, expirés) qui
/// sont correctement acceptés ou <b>rejetés</b> par le vrai pipeline de vérification (DEV-17).
/// Acceptation : <c>Simulator_ForgedWebhook_IsRejected</c>.
/// </summary>
public sealed class PspSimulatorTests : IClassFixture<PostgresFixture>
{
    // Faux secret de TEST uniquement (aucun secret réel) ; annotation gitleaks pour lever le faux positif.
    private const string Secret = "whsec_sim_dev18"; // gitleaks:allow

    private readonly PostgresFixture _fixture;

    public PspSimulatorTests(PostgresFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Simulator_ValidWebhook_IsAccepted_AndPaysOrder()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, 5000, "MAD");
        var webhook = PspWebhookBuilder.BuildPaymentSucceeded(order.Id, 5000, "MAD", Secret, WebhookMode.Valid);

        var result = await Handler(ctx).HandleAsync(webhook.Payload, webhook.SignatureHeader);

        Assert.True(result.IsSuccess, result.Error);
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Paid, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Simulator_ForgedWebhook_IsRejected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, 5000, "MAD");
        // Le simulateur signe avec un mauvais secret (attaquant).
        var webhook = PspWebhookBuilder.BuildPaymentSucceeded(order.Id, 5000, "MAD", Secret, WebhookMode.Forged);

        var result = await Handler(ctx).HandleAsync(webhook.Payload, webhook.SignatureHeader);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_SIGNATURE", result.ErrorCode); // → 401, commande non payée
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Simulator_ExpiredWebhook_IsRejected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, 5000, "MAD");
        // Signature correcte mais horodatage hors fenêtre 5 min (rejeu d'une vieille capture).
        var webhook = PspWebhookBuilder.BuildPaymentSucceeded(order.Id, 5000, "MAD", Secret, WebhookMode.Expired);

        var result = await Handler(ctx).HandleAsync(webhook.Payload, webhook.SignatureHeader);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_SIGNATURE", result.ErrorCode);

        await tx.RollbackAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private static ProcessPspWebhookHandler Handler(AppDbContext ctx)
        => new(ctx, new FakePaymentGateway(Secret), new TestClock());

    private static async Task<Order> SeedPendingOrderAsync(AppDbContext ctx, long amountCents, string currency)
    {
        var ev = new Event { OrganizerId = "org-1", Title = "Demo", StartsAt = DateTimeOffset.UtcNow.AddDays(10), Status = EventStatus.Published };
        var tt = new TicketType { Name = "GA", PriceCents = amountCents, Currency = currency, Quantity = 50, SoldCount = 0 };
        ev.TicketTypes.Add(tt);
        ctx.Events.Add(ev);
        await ctx.SaveChangesAsync();

        var order = new Order
        {
            BuyerId = "buyer-1",
            EventId = ev.Id,
            Status = OrderStatus.Pending,
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTimeOffset.UtcNow,
        };
        order.RecalculateTotal([(tt, 1)]);
        order.AttachPaymentIntent("pi_sim_dev18");
        ctx.Orders.Add(order);
        await ctx.SaveChangesAsync();
        return order;
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
