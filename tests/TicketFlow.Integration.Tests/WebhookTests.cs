namespace TicketFlow.Integration.Tests;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Webhooks;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Persistence;

/// <summary>
/// Tests d'intégration DEV-17 (webhook PSP : HMAC + dédup + réconciliation) contre PostgreSQL.
/// Chaque test travaille dans une transaction annulée (rollback). La passerelle factice signe/vérifie
/// avec le même schéma HMAC que Stripe, sans aucun secret réel.
/// </summary>
public sealed class WebhookTests : IClassFixture<PostgresFixture>
{
    private const string Secret = "whsec_test_dev17";

    private readonly PostgresFixture _fixture;

    public WebhookTests(PostgresFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Webhook_ValidPayment_MarksOrderPaid_AndReconciles()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, amountCents: 5000, currency: "MAD");
        var (payload, signature) = SignedEvent("evt_pay_1", order.Id, 5000, "MAD");

        var result = await Handler(ctx).HandleAsync(payload, signature);

        Assert.True(result.IsSuccess, result.Error);
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Paid, reloaded.Status);
        Assert.NotNull(reloaded.PaidAt);

        var evt = await ctx.WebhookEvents.AsNoTracking().SingleAsync(w => w.ExternalId == "evt_pay_1");
        Assert.True(evt.Processed);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Webhook_ReplayIsIgnored()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, amountCents: 5000, currency: "MAD");
        var (payload, signature) = SignedEvent("evt_replay", order.Id, 5000, "MAD");

        // 1re livraison : la commande passe à Paid.
        var first = await Handler(ctx).HandleAsync(payload, signature);
        Assert.True(first.IsSuccess, first.Error);

        // 2e livraison du MÊME événement : ignorée (idempotent), aucune erreur, aucun double traitement.
        var replay = await Handler(ctx).HandleAsync(payload, signature);
        Assert.True(replay.IsSuccess, replay.Error);

        // Un seul WebhookEvent enregistré pour cet id, commande toujours Paid.
        var count = await ctx.WebhookEvents.AsNoTracking().CountAsync(w => w.ExternalId == "evt_replay");
        Assert.Equal(1, count);
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Paid, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Webhook_ForgedSignature_IsRejected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, amountCents: 5000, currency: "MAD");
        var payload = Payload("evt_forged", order.Id, 5000, "MAD");
        // Signé avec un MAUVAIS secret → HMAC ne correspond pas (webhook forgé).
        var forgedSignature = FakePaymentGateway.Sign(payload, "attacker_secret");

        var result = await Handler(ctx).HandleAsync(payload, forgedSignature);

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_SIGNATURE", result.ErrorCode); // → 401 côté endpoint

        // Rien n'a été enregistré, la commande reste Pending.
        Assert.Equal(0, await ctx.WebhookEvents.AsNoTracking().CountAsync(w => w.ExternalId == "evt_forged"));
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Webhook_AmountMismatch_DoesNotPay()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, amountCents: 5000, currency: "MAD");
        // Signature valide mais montant falsifié (T03) : le serveur ne paie pas.
        var (payload, signature) = SignedEvent("evt_mismatch", order.Id, 9999, "MAD");

        var result = await Handler(ctx).HandleAsync(payload, signature);

        Assert.True(result.IsSuccess, result.Error); // 200 (ack), mais fail-closed sur le paiement
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, reloaded.Status);

        var evt = await ctx.WebhookEvents.AsNoTracking().SingleAsync(w => w.ExternalId == "evt_mismatch");
        Assert.False(evt.Processed); // enregistré pour dédup/audit, mais non appliqué

        await tx.RollbackAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private static ProcessPspWebhookHandler Handler(AppDbContext ctx)
        => new(ctx, new FakePaymentGateway(Secret), new TestClock());

    private static async Task<Order> SeedPendingOrderAsync(AppDbContext ctx, long amountCents, string currency)
    {
        var ev = new Event { OrganizerId = "org-1", Title = "Concert", StartsAt = DateTimeOffset.UtcNow.AddDays(10), Status = EventStatus.Published };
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
        order.AttachPaymentIntent("pi_test_dev17");
        ctx.Orders.Add(order);
        await ctx.SaveChangesAsync();
        return order;
    }

    private static string Payload(string eventId, Guid orderId, long amountCents, string currency)
        => $$"""{"id":"{{eventId}}","type":"payment_intent.succeeded","orderId":"{{orderId}}","amountCents":{{amountCents}},"currency":"{{currency}}"}""";

    private static (string Payload, string Signature) SignedEvent(string eventId, Guid orderId, long amountCents, string currency)
    {
        var payload = Payload(eventId, orderId, amountCents, currency);
        return (payload, FakePaymentGateway.Sign(payload, Secret));
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
