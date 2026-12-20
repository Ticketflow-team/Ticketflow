namespace TicketFlow.Integration.Tests.Audit;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Admin;
using TicketFlow.Domain.Audit;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Audit;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Persistence;

/// <summary>
/// Tests DEV-22 (journal d'audit chaîné par hash, UC8 — acceptation « Chaîne vérifiable »).
/// Les hash sont vérifiés d'abord purement (domaine), puis la chaîne complète est écrite et vérifiée
/// contre PostgreSQL, y compris la détection d'une falsification. Transaction annulée (rollback) par test.
/// </summary>
public sealed class AuditChainTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public AuditChainTests(PostgresFixture fixture) => _fixture = fixture;

    // ── Hash pur (domaine, sans base) ─────────────────────────────────────────────

    [Fact]
    public void AuditHash_IsDeterministic_ForSameInputs()
    {
        var ts = DateTimeOffset.Parse("2026-12-20T10:00:00.123456Z", System.Globalization.CultureInfo.InvariantCulture);
        var a = AuditHash.Compute(AuditHash.GenesisPrevHash, ts, "admin", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":1}");
        var b = AuditHash.Compute(AuditHash.GenesisPrevHash, ts, "admin", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":1}");

        Assert.Equal(a, b);
        Assert.Equal(64, a.Length); // SHA-256 hex
    }

    [Fact]
    public void AuditHash_ChangesWhenAnyFieldChanges()
    {
        var ts = DateTimeOffset.Parse("2026-12-20T10:00:00.123456Z", System.Globalization.CultureInfo.InvariantCulture);
        var baseHash = AuditHash.Compute(AuditHash.GenesisPrevHash, ts, "admin", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":1}");

        Assert.NotEqual(baseHash, AuditHash.Compute(AuditHash.GenesisPrevHash, ts, "mallory", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":1}"));
        Assert.NotEqual(baseHash, AuditHash.Compute(AuditHash.GenesisPrevHash, ts, "admin", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":2}"));
        Assert.NotEqual(baseHash, AuditHash.Compute("deadbeef", ts, "admin", "ORDER_REFUNDED", "Order", "id-1", "{\"x\":1}"));
    }

    // ── Chaîne complète (contre PostgreSQL) ───────────────────────────────────────

    [SkippableFact]
    public async Task Chain_OfTransitions_VerifiesValid()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var audit = Audit(ctx);
        await audit.AppendAsync("psp:evt_1", "ORDER_PAID", "Order", "o-1", new { AmountCents = 5000, Currency = "MAD" });
        await audit.AppendAsync("admin-1", "ORDER_REFUNDED", "Order", "o-1", new { Reason = "no-show" });
        await audit.AppendAsync("controller-7", "TICKET_VALIDATED", "Ticket", "t-9", new { Gate = "A" });

        var result = await audit.VerifyAsync();

        Assert.True(result.Valid, result.Reason);
        Assert.Equal(3, result.EntriesChecked);
        Assert.Null(result.BrokenAtSeq);

        // La toute première entrée s'enracine sur le hash genèse.
        var first = await ctx.AuditLog.AsNoTracking().OrderBy(a => a.Seq).FirstAsync();
        Assert.Equal(AuditHash.GenesisPrevHash, first.PrevHash);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Chain_TamperedPayload_IsDetected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var audit = Audit(ctx);
        await audit.AppendAsync("psp:evt_1", "ORDER_PAID", "Order", "o-1", new { AmountCents = 5000 });
        await audit.AppendAsync("admin-1", "ORDER_REFUNDED", "Order", "o-1", new { Reason = "no-show" });
        await audit.AppendAsync("controller-7", "TICKET_VALIDATED", "Ticket", "t-9", new { Gate = "A" });

        // Un attaquant réécrit le contenu d'une entrée sans recalculer son hash (falsification).
        var entries = await ctx.AuditLog.OrderBy(a => a.Seq).ToListAsync();
        var victim = entries[1];
        victim.PayloadJson = "{\"Reason\":\"REMBOURSEMENT EFFACÉ\"}";
        await ctx.SaveChangesAsync();

        var result = await audit.VerifyAsync();

        Assert.False(result.Valid);
        Assert.Equal("HASH_MISMATCH", result.Reason);
        Assert.Equal(victim.Seq, result.BrokenAtSeq);
        Assert.Equal(1, result.EntriesChecked); // la 1re entrée était intacte

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Chain_TamperedPrevHash_IsDetected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var audit = Audit(ctx);
        await audit.AppendAsync("psp:evt_1", "ORDER_PAID", "Order", "o-1", new { AmountCents = 5000 });
        await audit.AppendAsync("admin-1", "ORDER_REFUNDED", "Order", "o-1", new { Reason = "no-show" });

        // Rupture du chaînage : on casse le lien PrevHash de la 2e entrée.
        var entries = await ctx.AuditLog.OrderBy(a => a.Seq).ToListAsync();
        entries[1].PrevHash = AuditHash.GenesisPrevHash;
        await ctx.SaveChangesAsync();

        var result = await audit.VerifyAsync();

        Assert.False(result.Valid);
        Assert.Equal("PREV_HASH_MISMATCH", result.Reason);
        Assert.Equal(entries[1].Seq, result.BrokenAtSeq);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Refund_WritesVerifiableAuditEntry()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var audit = Audit(ctx);
        var order = await SeedPaidOrderAsync(ctx, 5000, "MAD", "pi_test_dev22");

        var handler = new RefundOrderHandler(ctx, new FakePaymentGateway(), audit);
        var result = await handler.HandleAsync(new RefundOrderCommand(order.Id, "Client no-show", "idem-1", "admin-42"));
        Assert.True(result.IsSuccess, result.Error);

        // Une entrée d'audit vérifiable a été écrite pour la transition de remboursement.
        var entry = await ctx.AuditLog.AsNoTracking().SingleAsync(a => a.Action == "ORDER_REFUNDED");
        Assert.Equal("admin-42", entry.Actor);
        Assert.Equal(order.Id.ToString("D"), entry.EntityId);

        var verification = await audit.VerifyAsync();
        Assert.True(verification.Valid, verification.Reason);

        await tx.RollbackAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private static HashChainedAuditLog Audit(AppDbContext ctx) => new(ctx, new TestClock());

    private static async Task<Order> SeedPaidOrderAsync(AppDbContext ctx, long amountCents, string currency, string paymentIntentId)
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
        order.AttachPaymentIntent(paymentIntentId);
        order.MarkAsPaid(order.AmountCents, order.Currency, DateTimeOffset.UtcNow);
        ctx.Orders.Add(order);
        await ctx.SaveChangesAsync();
        return order;
    }

    private sealed class TestClock : IClock
    {
        public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
    }
}
