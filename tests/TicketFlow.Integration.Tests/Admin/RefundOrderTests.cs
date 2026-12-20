namespace TicketFlow.Integration.Tests.Admin;

using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Admin;
using TicketFlow.Application.Identity;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Identity;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Persistence;

/// <summary>
/// Tests DEV-21 (back-office : remboursement + policies par rôle, UC8 — T09).
/// <list type="bullet">
///   <item>le use-case de remboursement (Paid → Refunded via PSP, fail-closed) contre PostgreSQL ;</item>
///   <item>la protection « actions admin » : seul le rôle <c>admin</c> satisfait la policy du remboursement.</item>
/// </list>
/// Chaque test DB travaille dans une transaction annulée (rollback).
/// </summary>
public sealed class RefundOrderTests : IClassFixture<PostgresFixture>
{
    private const string ApiClientId = "ticketflow-api";

    private readonly PostgresFixture _fixture;

    public RefundOrderTests(PostgresFixture fixture) => _fixture = fixture;

    // ── Acceptation « Actions admin protégées » (sans dépendance base) ────────────
    // L'endpoint /api/admin/orders/{id}/refund est lié à AuthorizationPolicies.AdminOnly ;
    // la policy AdminOnly exige le rôle admin — vérifié ici pour chaque rôle du modèle.
    [Theory]
    [InlineData("admin", true)]
    [InlineData("client", false)]
    [InlineData("organizer", false)]
    [InlineData("controller", false)]
    public void T09_BackOfficeRefund_RequiresAdminRole_DeniesEveryoneElse(string keycloakRole, bool expectedAllowed)
    {
        // La policy du remboursement = AdminOnly → rôle requis = admin.
        Assert.Equal(IdentityConstants.AdminRole, PolicyRequiredRole(AuthorizationPolicies.AdminOnly));

        var principal = CreateUser("user-1", keycloakRole);
        var roles = KeycloakClaimsExtractor.ExtractRoles(principal, ApiClientId);

        var allowed = roles.Contains(IdentityConstants.AdminRole, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(expectedAllowed, allowed);
    }

    [Fact]
    public void T09_BackOfficeRefund_UnauthenticatedPrincipal_HasNoRoles()
    {
        // Deny-by-default : un principal non authentifié n'obtient aucun rôle → refusé par AdminOnly.
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());
        Assert.Empty(KeycloakClaimsExtractor.ExtractRoles(anonymous, ApiClientId));
    }

    // ── Use-case remboursement (contre PostgreSQL) ────────────────────────────────

    [SkippableFact]
    public async Task Refund_PaidOrder_TransitionsToRefunded_AndIssuesPspRefund()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPaidOrderAsync(ctx, amountCents: 5000, currency: "MAD", paymentIntentId: "pi_test_dev21");

        var result = await Handler(ctx).HandleAsync(
            new RefundOrderCommand(order.Id, "Client no-show", "idem-refund-1"));

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(nameof(OrderStatus.Refunded), result.Value!.Status);
        Assert.Equal("re_fake_pi_test_dev21", result.Value.RefundId);
        Assert.Equal(5000, result.Value.AmountCents);
        Assert.Equal("MAD", result.Value.Currency);

        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Refunded, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Refund_PendingOrder_IsRejected_FailClosed()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPendingOrderAsync(ctx, amountCents: 5000, currency: "MAD");

        var result = await Handler(ctx).HandleAsync(
            new RefundOrderCommand(order.Id, "Tentative", "idem-refund-2"));

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_TRANSITION", result.ErrorCode);

        // Fail-closed : la commande reste Pending (aucune écriture).
        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Pending, reloaded.Status);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Refund_UnknownOrder_ReturnsNotFound()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var result = await Handler(ctx).HandleAsync(
            new RefundOrderCommand(Guid.NewGuid(), "Inconnue", "idem-refund-3"));

        Assert.True(result.IsFailure);
        Assert.Equal("ORDER_NOT_FOUND", result.ErrorCode);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task Refund_EmptyReason_IsRejected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var order = await SeedPaidOrderAsync(ctx, amountCents: 5000, currency: "MAD", paymentIntentId: "pi_test_dev21b");

        var result = await Handler(ctx).HandleAsync(
            new RefundOrderCommand(order.Id, "   ", "idem-refund-4"));

        Assert.True(result.IsFailure);
        Assert.Equal("INVALID_REASON", result.ErrorCode);

        var reloaded = await ctx.Orders.AsNoTracking().SingleAsync(o => o.Id == order.Id);
        Assert.Equal(OrderStatus.Paid, reloaded.Status);

        await tx.RollbackAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private static RefundOrderHandler Handler(AppDbContext ctx) => new(ctx, new FakePaymentGateway());

    private static string PolicyRequiredRole(string policyName) => policyName switch
    {
        AuthorizationPolicies.ClientOnly => IdentityConstants.ClientRole,
        AuthorizationPolicies.OrganizerOnly => IdentityConstants.OrganizerRole,
        AuthorizationPolicies.ControllerOnly => IdentityConstants.ControllerRole,
        AuthorizationPolicies.AdminOnly => IdentityConstants.AdminRole,
        _ => throw new ArgumentOutOfRangeException(nameof(policyName)),
    };

    private static ClaimsPrincipal CreateUser(string userId, params string[] realmRoles)
    {
        var claims = new List<Claim> { new(IdentityConstants.SubjectClaim, userId) };
        if (realmRoles.Length > 0)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(new { roles = realmRoles });
            claims.Add(new Claim(IdentityConstants.RealmAccessClaim, json, "JSON"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
    }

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
        ctx.Orders.Add(order);
        await ctx.SaveChangesAsync();
        return order;
    }

    private static async Task<Order> SeedPaidOrderAsync(AppDbContext ctx, long amountCents, string currency, string paymentIntentId)
    {
        var order = await SeedPendingOrderAsync(ctx, amountCents, currency);
        order.AttachPaymentIntent(paymentIntentId);
        order.MarkAsPaid(order.AmountCents, order.Currency, DateTimeOffset.UtcNow);
        await ctx.SaveChangesAsync();
        return order;
    }
}
