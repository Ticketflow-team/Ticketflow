namespace TicketFlow.Integration.Tests;

using System.Collections;
using System.Linq.Expressions;
using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Query;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Org.BouncyCastle.Crypto.Parameters;
using TicketFlow.Api.Modules;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ticketing;
using TicketFlow.Application.Webhooks;
using TicketFlow.Domain.Audit;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Fraud;
using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Ticketing;

/// <summary>
/// DEV-20 unit, security/abuse (T04, T08, T25) and PostgreSQL integration tests for
/// ticket issuance, client queries, rotating QR generation, and anti-double-scan validation.
/// </summary>
public sealed class TicketValidationTests : IClassFixture<PostgresFixture>
{
    private const string WebhookTestSecret = "whsec_dev20_test"; // gitleaks:allow

    private readonly PostgresFixture _fixture;

    public TicketValidationTests(PostgresFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task IssueForPaidOrder_CreatesOneTicketPerUnit_WithUniqueRotationSecrets()
    {
        var db = new FakeAppDbContext();
        var (keyStore, _) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 0, TimeSpan.Zero));
        var issuer = new TicketIssuer(db, keyStore, clock);

        var order = CreatePaidOrder("buyer-alice", [(2, 10000), (1, 25000)]);
        var tickets = await issuer.IssueForPaidOrderAsync(order);

        Assert.Equal(3, tickets.Count);
        Assert.Equal(3, db.TicketStore.Count);
        Assert.All(tickets, t =>
        {
            Assert.Equal(order.Id, t.OrderId);
            Assert.Equal("buyer-alice", t.OwnerId);
            Assert.Equal(keyStore.ActiveKeyId, t.SigningKeyId);
            Assert.Equal(TicketStatus.Valid, t.Status);
            Assert.False(string.IsNullOrWhiteSpace(t.RotationSecret));
            Assert.Equal(clock.UtcNow, t.IssuedAt);
        });
        Assert.Equal(3, tickets.Select(t => t.RotationSecret).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public async Task IssueForPaidOrder_IsIdempotent_DoesNotDuplicateTickets()
    {
        var db = new FakeAppDbContext();
        var (keyStore, _) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 0, TimeSpan.Zero));
        var issuer = new TicketIssuer(db, keyStore, clock);

        var order = CreatePaidOrder("buyer-alice", [(2, 15000)]);
        var first = await issuer.IssueForPaidOrderAsync(order);
        var second = await issuer.IssueForPaidOrderAsync(order);

        Assert.Equal(2, first.Count);
        Assert.Equal(2, second.Count);
        Assert.Equal(2, db.TicketStore.Count);
        Assert.Equal(first.Select(t => t.Id).Order(), second.Select(t => t.Id).Order());
    }

    [Fact]
    public async Task IssueForPaidOrder_RejectsUnpaidOrder_FailClosed()
    {
        var db = new FakeAppDbContext();
        var (keyStore, _) = CreateSigner();
        var clock = new MutableClock(DateTimeOffset.UtcNow);
        var issuer = new TicketIssuer(db, keyStore, clock);

        var pending = new Order
        {
            BuyerId = "buyer-alice",
            EventId = Guid.CreateVersion7(),
            Status = OrderStatus.Pending,
            AmountCents = 10000,
            Currency = "MAD",
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            CreatedAt = clock.UtcNow,
        };
        pending.Items.Add(new OrderItem { OrderId = pending.Id, TicketTypeId = Guid.CreateVersion7(), Quantity = 2, UnitPriceCents = 5000 });

        var tickets = await issuer.IssueForPaidOrderAsync(pending);

        Assert.Empty(tickets);
        Assert.Empty(db.TicketStore);
    }

    [Fact]
    public async Task Webhook_PaidOrder_AutomaticallyIssuesTickets_Atomically()
    {
        var db = new FakeAppDbContext();
        var (keyStore, _) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 0, TimeSpan.Zero));
        var issuer = new TicketIssuer(db, keyStore, clock);
        var webhookHandler = new ProcessPspWebhookHandler(db, new FakePaymentGateway(WebhookTestSecret), clock, issuer);

        var order = new Order
        {
            BuyerId = "buyer-alice",
            EventId = Guid.CreateVersion7(),
            Status = OrderStatus.Pending,
            AmountCents = 20000,
            Currency = "MAD",
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            CreatedAt = clock.UtcNow,
        };
        db.OrderStore.Add(order);
        db.OrderItemStore.Add(new OrderItem
        {
            OrderId = order.Id,
            TicketTypeId = Guid.CreateVersion7(),
            Quantity = 2,
            UnitPriceCents = 10000,
        });

        var payload = $$"""{"id":"evt_dev20_ok","type":"payment_intent.succeeded","orderId":"{{order.Id}}","amountCents":20000,"currency":"MAD"}""";
        var signature = FakePaymentGateway.Sign(payload, WebhookTestSecret);

        var result = await webhookHandler.HandleAsync(payload, signature);

        Assert.True(result.IsSuccess, result.Error);
        Assert.Equal(OrderStatus.Paid, order.Status);
        Assert.Equal(2, db.TicketStore.Count);
        Assert.Equal(1, db.SaveChangesCount);
    }

    [Fact]
    public async Task T04_T08_TicketQueries_ReturnsOnlyOwnTickets_IsolatesOtherClients()
    {
        var db = new FakeAppDbContext();
        var aliceTicket = SeedTicket(db, "buyer-alice");
        var bobTicket = SeedTicket(db, "buyer-bob");
        var queries = new TicketQueries(db);

        var aliceList = await queries.GetMyTicketsAsync("buyer-alice");
        var bobViewingAlice = await queries.GetMyTicketAsync(aliceTicket.Id, "buyer-bob");
        var aliceViewingOwn = await queries.GetMyTicketAsync(aliceTicket.Id, "buyer-alice");

        Assert.Single(aliceList);
        Assert.Equal(aliceTicket.Id, aliceList[0].Id);
        Assert.Null(bobViewingAlice);
        Assert.NotNull(aliceViewingOwn);
        Assert.Equal(aliceTicket.Id, aliceViewingOwn!.Id);
        Assert.NotEqual(bobTicket.Id, aliceViewingOwn.Id);
    }

    [Fact]
    public async Task IssueQr_ValidOwnedTicket_ReturnsSignedTokenAndExpiresInSeconds()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var handler = new IssueTicketQrHandler(db, signer, clock);
        var result = await handler.HandleAsync(ticket.Id, "buyer-alice");

        Assert.True(result.IsSuccess, result.Error);
        Assert.NotNull(result.Value);
        Assert.False(string.IsNullOrWhiteSpace(result.Value!.Token));
        Assert.InRange(result.Value.ExpiresInSeconds, 1, 30);

        var verification = signer.VerifyToken(result.Value.Token, clock.UtcNow);
        Assert.True(verification.SignatureValid);
        Assert.False(verification.Expired);
        Assert.Equal(ticket.Id, verification.TicketId);
        Assert.True(signer.VerifyRotationProof(verification, ticket.RotationSecret));
    }

    [Fact]
    public async Task T04_T08_IssueQr_RejectsNonOwner_WithForbidden()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var handler = new IssueTicketQrHandler(db, signer, clock);
        var result = await handler.HandleAsync(ticket.Id, "attacker-bob");

        Assert.True(result.IsFailure);
        Assert.Equal("TICKET_FORBIDDEN", result.ErrorCode);
    }

    [Theory]
    [InlineData(TicketStatus.Used, "TICKET_ALREADY_USED")]
    [InlineData(TicketStatus.Cancelled, "TICKET_CANCELLED")]
    public async Task IssueQr_RejectsNonValidTicketStatus(TicketStatus status, string expectedCode)
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice", status);

        var handler = new IssueTicketQrHandler(db, signer, clock);
        var result = await handler.HandleAsync(ticket.Id, "buyer-alice");

        Assert.True(result.IsFailure);
        Assert.Equal(expectedCode, result.ErrorCode);
    }

    [Fact]
    public async Task IssueQr_RejectsUnknownTicket()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(DateTimeOffset.UtcNow);

        var handler = new IssueTicketQrHandler(db, signer, clock);
        var result = await handler.HandleAsync(Guid.CreateVersion7(), "buyer-alice");

        Assert.True(result.IsFailure);
        Assert.Equal("TICKET_NOT_FOUND", result.ErrorCode);
    }

    [Fact]
    public async Task Validate_ValidRotatingQr_ConsumesTicket_LogsValidScan_AndAppendsAudit()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var audit = new RecordingAuditLog();
        var ticket = SeedTicket(db, "buyer-alice");

        var issueHandler = new IssueTicketQrHandler(db, signer, clock);
        var qr = await issueHandler.HandleAsync(ticket.Id, "buyer-alice");
        Assert.True(qr.IsSuccess);

        var validateHandler = new ValidateTicketHandler(db, signer, clock, audit);
        var result = await validateHandler.HandleAsync(qr.Value!.Token, "controller-gate-1");

        Assert.True(result.Valid);
        Assert.Equal("VALID", result.Reason);
        Assert.Equal(TicketStatus.Used, ticket.Status);
        var scan = Assert.Single(db.TicketScanStore);
        Assert.Equal(ticket.Id, scan.TicketId);
        Assert.Equal("controller-gate-1", scan.ControllerId);
        Assert.Equal(ScanResult.Valid, scan.Result);
        Assert.Single(audit.Entries);
        Assert.Equal("TICKET_VALIDATED", audit.Entries[0].Action);
    }

    [Fact]
    public async Task T25_Validate_DoubleScan_IsRejected_AndLogsAlreadyScanned()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var qr = await new IssueTicketQrHandler(db, signer, clock).HandleAsync(ticket.Id, "buyer-alice");
        var validateHandler = new ValidateTicketHandler(db, signer, clock);

        var first = await validateHandler.HandleAsync(qr.Value!.Token, "controller-1");
        var second = await validateHandler.HandleAsync(qr.Value.Token, "controller-2");

        Assert.True(first.Valid);
        Assert.False(second.Valid);
        Assert.Equal("TICKET_ALREADY_USED", second.Reason);
        Assert.Equal(2, db.TicketScanStore.Count);
        Assert.Equal(ScanResult.Valid, db.TicketScanStore[0].Result);
        Assert.Equal(ScanResult.AlreadyScanned, db.TicketScanStore[1].Result);
    }

    [Fact]
    public async Task T25_Validate_ExpiredQrAfter30Seconds_IsRejected_AndLogsExpired()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var qr = await new IssueTicketQrHandler(db, signer, clock).HandleAsync(ticket.Id, "buyer-alice");
        Assert.True(qr.IsSuccess);

        // Rejeu d'une capture d'écran 31 secondes plus tard (fenêtre rotative expirée).
        clock.Advance(TimeSpan.FromSeconds(31));

        var validateHandler = new ValidateTicketHandler(db, signer, clock);
        var result = await validateHandler.HandleAsync(qr.Value!.Token, "controller-1");

        Assert.False(result.Valid);
        Assert.Equal("TICKET_QR_EXPIRED", result.Reason);
        Assert.Equal(TicketStatus.Valid, ticket.Status);
        var scan = Assert.Single(db.TicketScanStore);
        Assert.Equal(ScanResult.Expired, scan.Result);
    }

    [Fact]
    public async Task T25_Validate_ForgedOrTamperedQr_IsRejected_FailClosed()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var (_, attackerSigner) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var forgedToken = attackerSigner.IssueToken(ticket.Id, ticket.RotationSecret, clock.UtcNow, out _);
        var validateHandler = new ValidateTicketHandler(db, signer, clock);
        var result = await validateHandler.HandleAsync(forgedToken, "controller-1");

        Assert.False(result.Valid);
        Assert.Equal("INVALID_SIGNATURE", result.Reason);
        Assert.Equal(TicketStatus.Valid, ticket.Status);
        Assert.Empty(db.TicketScanStore);
    }

    [Fact]
    public async Task T25_Validate_WrongRotationProof_IsRejected_AndLogsInvalidSignature()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        // Jeton signé par la clé active mais lié à un mauvais secret de rotation.
        var mismatchedProofToken = signer.IssueToken(ticket.Id, "wrong-per-ticket-secret", clock.UtcNow, out _);
        var validateHandler = new ValidateTicketHandler(db, signer, clock);
        var result = await validateHandler.HandleAsync(mismatchedProofToken, "controller-1");

        Assert.False(result.Valid);
        Assert.Equal("INVALID_ROTATION_PROOF", result.Reason);
        Assert.Equal(TicketStatus.Valid, ticket.Status);
        var scan = Assert.Single(db.TicketScanStore);
        Assert.Equal(ScanResult.InvalidSignature, scan.Result);
    }

    [Fact]
    public async Task Validate_CancelledTicket_IsRejected_AndLogsScan()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var qr = await new IssueTicketQrHandler(db, signer, clock).HandleAsync(ticket.Id, "buyer-alice");
        Assert.True(qr.IsSuccess);

        // Annulation du billet après génération du QR (ex. remboursement).
        Assert.True(ticket.Cancel().IsSuccess);

        var result = await new ValidateTicketHandler(db, signer, clock).HandleAsync(qr.Value!.Token, "controller-1");

        Assert.False(result.Valid);
        Assert.Equal("TICKET_CANCELLED", result.Reason);
        var scan = Assert.Single(db.TicketScanStore);
        Assert.Equal(ScanResult.InvalidSignature, scan.Result);
    }

    [Fact]
    public async Task Validate_KeyRotation_TokenSignedWithPreviousKey_StillValidates()
    {
        var db = new FakeAppDbContext();
        var clock = new MutableClock(new DateTimeOffset(2026, 6, 15, 18, 0, 5, TimeSpan.Zero));
        var ticket = SeedTicket(db, "buyer-alice");

        var oldSeed = RandomNumberGenerator.GetBytes(32);
        var oldPublicKey = new Ed25519PrivateKeyParameters(oldSeed, 0).GeneratePublicKey().GetEncoded();
        var oldSigner = new Ed25519TicketSigner(new Ed25519TicketKeyStore(new TicketingOptions
        {
            SigningKeyId = "k-2026-01",
            SigningKeyBase64 = Convert.ToBase64String(oldSeed),
        }));

        var qr = await new IssueTicketQrHandler(db, oldSigner, clock).HandleAsync(ticket.Id, "buyer-alice");
        Assert.True(qr.IsSuccess);

        var newSeed = RandomNumberGenerator.GetBytes(32);
        var rotatedOptions = new TicketingOptions
        {
            SigningKeyId = "k-2026-02",
            SigningKeyBase64 = Convert.ToBase64String(newSeed),
        };
        rotatedOptions.PreviousPublicKeys["k-2026-01"] = Convert.ToBase64String(oldPublicKey);
        var rotatedSigner = new Ed25519TicketSigner(new Ed25519TicketKeyStore(rotatedOptions));

        var result = await new ValidateTicketHandler(db, rotatedSigner, clock).HandleAsync(qr.Value!.Token, "controller-1");

        Assert.True(result.Valid);
        Assert.Equal("VALID", result.Reason);
        Assert.Equal(TicketStatus.Used, ticket.Status);
    }

    [Fact]
    public async Task Validate_EmptyControllerId_IsRejected_FailClosed()
    {
        var db = new FakeAppDbContext();
        var (_, signer) = CreateSigner();
        var clock = new MutableClock(DateTimeOffset.UtcNow);
        var ticket = SeedTicket(db, "buyer-alice");

        var token = signer.IssueToken(ticket.Id, ticket.RotationSecret, clock.UtcNow, out _);
        var result = await new ValidateTicketHandler(db, signer, clock).HandleAsync(token, "   ");

        Assert.False(result.Valid);
        Assert.Equal("INVALID_CONTROLLER", result.Reason);
        Assert.Equal(TicketStatus.Valid, ticket.Status);
    }

    [Fact]
    public void AddTicketingModule_RegistersAllTicketingHandlersAndQueries()
    {
        var config = new ConfigurationBuilder().Build();
        var services = new ServiceCollection();
        services.AddSingleton<IAppDbContext>(new FakeAppDbContext());
        services.AddSingleton<IClock>(new MutableClock(DateTimeOffset.UtcNow));
        services.AddTicketingInfrastructure(config);
        services.AddTicketingModule();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();

        Assert.IsType<TicketIssuer>(scope.ServiceProvider.GetRequiredService<ITicketIssuer>());
        Assert.IsType<TicketQueries>(scope.ServiceProvider.GetRequiredService<ITicketQueries>());
        Assert.IsType<IssueTicketQrHandler>(scope.ServiceProvider.GetRequiredService<IIssueTicketQrHandler>());
        Assert.IsType<ValidateTicketHandler>(scope.ServiceProvider.GetRequiredService<IValidateTicketHandler>());
    }

    [SkippableFact]
    public async Task Postgres_EndToEnd_WebhookIssuesTickets_QrRotates_AndDoubleScanRejected()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var clock = new MutableClock(DateTimeOffset.UtcNow);
        var (keyStore, signer) = CreateSigner();

        var ev = new Event { OrganizerId = "org-1", Title = "Festival", StartsAt = clock.UtcNow.AddDays(5), Status = EventStatus.Published };
        var tt = new TicketType { Name = "VIP", PriceCents = 12000, Currency = "MAD", Quantity = 20, SoldCount = 0 };
        ev.TicketTypes.Add(tt);
        ctx.Events.Add(ev);
        await ctx.SaveChangesAsync();

        var order = new Order
        {
            BuyerId = "buyer-pg-1",
            EventId = ev.Id,
            Status = OrderStatus.Pending,
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            CreatedAt = clock.UtcNow,
        };
        order.RecalculateTotal([(tt, 1)]);
        order.AttachPaymentIntent("pi_dev20_pg");
        ctx.Orders.Add(order);
        await ctx.SaveChangesAsync();

        var issuer = new TicketIssuer(ctx, keyStore, clock);
        var webhook = new ProcessPspWebhookHandler(ctx, new FakePaymentGateway(WebhookTestSecret), clock, issuer);
        var payload = $$"""{"id":"evt_pg_dev20","type":"payment_intent.succeeded","orderId":"{{order.Id}}","amountCents":12000,"currency":"MAD"}""";
        var webhookResult = await webhook.HandleAsync(payload, FakePaymentGateway.Sign(payload, WebhookTestSecret));
        Assert.True(webhookResult.IsSuccess, webhookResult.Error);

        var queries = new TicketQueries(ctx);
        var myTickets = await queries.GetMyTicketsAsync("buyer-pg-1");
        var ticketDto = Assert.Single(myTickets);

        var qr = await new IssueTicketQrHandler(ctx, signer, clock).HandleAsync(ticketDto.Id, "buyer-pg-1");
        Assert.True(qr.IsSuccess, qr.Error);

        var validator = new ValidateTicketHandler(ctx, signer, clock);
        var first = await validator.HandleAsync(qr.Value!.Token, "controller-pg-1");
        var second = await validator.HandleAsync(qr.Value.Token, "controller-pg-2");

        Assert.True(first.Valid);
        Assert.False(second.Valid);
        Assert.Equal("TICKET_ALREADY_USED", second.Reason);

        var scans = await ctx.TicketScans.AsNoTracking().Where(s => s.TicketId == ticketDto.Id).ToListAsync();
        Assert.Equal(2, scans.Count);

        await tx.RollbackAsync();
    }

    // ── Helpers ─────────────────────────────────────────────────────────────────

    private sealed record SignerFixture(
        ITicketKeyStore Store,
        Ed25519TicketSigner Signer);

    private static SignerFixture CreateSigner()
    {
        var seed = RandomNumberGenerator.GetBytes(32);
        var options = new TicketingOptions
        {
            SigningKeyId = "k-dev20-test",
            SigningKeyBase64 = Convert.ToBase64String(seed),
            RotationWindowSeconds = 30,
        };
        var keyStore = new Ed25519TicketKeyStore(options);
        return new SignerFixture(keyStore, new Ed25519TicketSigner(keyStore, options));
    }

    private static Order CreatePaidOrder(string buyerId, IReadOnlyList<(int Qty, long UnitPriceCents)> lines)
    {
        var order = new Order
        {
            BuyerId = buyerId,
            EventId = Guid.CreateVersion7(),
            Status = OrderStatus.Paid,
            AmountCents = lines.Sum(l => l.Qty * l.UnitPriceCents),
            Currency = "MAD",
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            CreatedAt = DateTimeOffset.UtcNow,
            PaidAt = DateTimeOffset.UtcNow,
        };
        foreach (var (qty, price) in lines)
        {
            order.Items.Add(new OrderItem
            {
                OrderId = order.Id,
                TicketTypeId = Guid.CreateVersion7(),
                Quantity = qty,
                UnitPriceCents = price,
            });
        }

        return order;
    }

    private static Ticket SeedTicket(FakeAppDbContext db, string ownerId, TicketStatus status = TicketStatus.Valid)
    {
        var ticket = new Ticket
        {
            OrderId = Guid.CreateVersion7(),
            OwnerId = ownerId,
            SigningKeyId = "k-dev20-test",
            Status = status,
            RotationSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
            IssuedAt = new DateTimeOffset(2026, 6, 15, 17, 0, 0, TimeSpan.Zero),
        };
        db.TicketStore.Add(ticket);
        return ticket;
    }

    private sealed class MutableClock(DateTimeOffset initial) : IClock
    {
        public DateTimeOffset UtcNow { get; private set; } = initial;

        public void Advance(TimeSpan delta) => UtcNow = UtcNow.Add(delta);
    }

    private sealed class RecordingAuditLog : IAuditLog
    {
        public List<(string Actor, string Action, string EntityType, string EntityId)> Entries { get; } = [];

        public Task AppendAsync(
            string actor,
            string action,
            string entityType,
            string entityId,
            object data,
            CancellationToken ct = default)
        {
            Entries.Add((actor, action, entityType, entityId));
            return Task.CompletedTask;
        }
    }

    private sealed class FakeAppDbContext : IAppDbContext
    {
        public List<Event> EventStore { get; } = [];
        public List<TicketType> TicketTypeStore { get; } = [];
        public List<Order> OrderStore { get; } = [];
        public List<OrderItem> OrderItemStore { get; } = [];
        public List<Ticket> TicketStore { get; } = [];
        public List<TicketScan> TicketScanStore { get; } = [];
        public List<WebhookEvent> WebhookEventStore { get; } = [];
        public List<AuditEntry> AuditLogStore { get; } = [];
        public List<FraudScore> FraudScoreStore { get; } = [];
        public List<TicketFlow.Domain.Identity.CustomerProfile> CustomerProfileStore { get; } = [];
        public int SaveChangesCount { get; private set; }

        public DbSet<Event> Events => new InMemoryDbSet<Event>(EventStore);
        public DbSet<TicketType> TicketTypes => new InMemoryDbSet<TicketType>(TicketTypeStore);
        public DbSet<Order> Orders => new InMemoryDbSet<Order>(OrderStore);
        public DbSet<OrderItem> OrderItems => new InMemoryDbSet<OrderItem>(OrderItemStore);
        public DbSet<Ticket> Tickets => new InMemoryDbSet<Ticket>(TicketStore);
        public DbSet<TicketScan> TicketScans => new InMemoryDbSet<TicketScan>(TicketScanStore);
        public DbSet<WebhookEvent> WebhookEvents => new InMemoryDbSet<WebhookEvent>(WebhookEventStore);
        public DbSet<AuditEntry> AuditLog => new InMemoryDbSet<AuditEntry>(AuditLogStore);
        public DbSet<FraudScore> FraudScores => new InMemoryDbSet<FraudScore>(FraudScoreStore);
        public DbSet<TicketFlow.Domain.Identity.CustomerProfile> CustomerProfiles => new InMemoryDbSet<TicketFlow.Domain.Identity.CustomerProfile>(CustomerProfileStore);

        public Task<int> SaveChangesAsync(CancellationToken ct = default)
        {
            SaveChangesCount++;
            return Task.FromResult(1);
        }
    }

    private sealed class InMemoryDbSet<T> : DbSet<T>, IQueryable<T>, IAsyncEnumerable<T>
        where T : class
    {
        private readonly List<T> _store;
        private readonly IQueryable<T> _queryable;

        public InMemoryDbSet(List<T> store)
        {
            _store = store;
            _queryable = store.AsQueryable();
        }

        public override IEntityType EntityType => throw new NotSupportedException();

        public Type ElementType => _queryable.ElementType;
        public Expression Expression => _queryable.Expression;
        public IQueryProvider Provider => new InMemoryAsyncQueryProvider(_queryable.Provider);

        public override EntityEntry<T> Add(T entity)
        {
            _store.Add(entity);
            return null!;
        }

        public IEnumerator<T> GetEnumerator() => _store.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => _store.GetEnumerator();

        public override IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new InMemoryAsyncEnumerator<T>(_store.GetEnumerator());
    }

    private sealed class InMemoryAsyncQueryProvider(IQueryProvider inner) : IAsyncQueryProvider
    {
        public IQueryable CreateQuery(Expression expression)
        {
            var cleaned = StripEfExtensionsVisitor.Strip(expression);
            var elementType = cleaned.Type.GetGenericArguments()[0];
            var queryableType = typeof(InMemoryAsyncQueryable<>).MakeGenericType(elementType);
            return (IQueryable)Activator.CreateInstance(queryableType, this, cleaned)!;
        }

        public IQueryable<TElement> CreateQuery<TElement>(Expression expression)
            => new InMemoryAsyncQueryable<TElement>(this, StripEfExtensionsVisitor.Strip(expression));

        public object? Execute(Expression expression)
            => inner.Execute(StripEfExtensionsVisitor.Strip(expression));

        public TResult Execute<TResult>(Expression expression)
            => inner.Execute<TResult>(StripEfExtensionsVisitor.Strip(expression));

        public TResult ExecuteAsync<TResult>(Expression expression, CancellationToken cancellationToken = default)
        {
            var cleaned = StripEfExtensionsVisitor.Strip(expression);
            var resultType = typeof(TResult);
            if (resultType.IsGenericType && resultType.GetGenericTypeDefinition() == typeof(Task<>))
            {
                var innerType = resultType.GetGenericArguments()[0];
                var executeMethod = typeof(IQueryProvider)
                    .GetMethods()
                    .Single(m => m.Name == nameof(IQueryProvider.Execute) && m.IsGenericMethod)
                    .MakeGenericMethod(innerType);
                var result = executeMethod.Invoke(inner, [cleaned]);
                var fromResultMethod = typeof(Task)
                    .GetMethod(nameof(Task.FromResult))!
                    .MakeGenericMethod(innerType);
                return (TResult)fromResultMethod.Invoke(null, [result])!;
            }

            return inner.Execute<TResult>(cleaned);
        }
    }

    private sealed class InMemoryAsyncQueryable<T>(InMemoryAsyncQueryProvider provider, Expression expression)
        : IOrderedQueryable<T>, IAsyncEnumerable<T>
    {
        public Type ElementType => typeof(T);
        public Expression Expression => expression;
        public IQueryProvider Provider => provider;

        public IEnumerator<T> GetEnumerator()
            => provider.Execute<IEnumerable<T>>(expression).GetEnumerator();

        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();

        public IAsyncEnumerator<T> GetAsyncEnumerator(CancellationToken cancellationToken = default)
            => new InMemoryAsyncEnumerator<T>(GetEnumerator());
    }

    private sealed class InMemoryAsyncEnumerator<T>(IEnumerator<T> inner) : IAsyncEnumerator<T>
    {
        public T Current => inner.Current;

        public ValueTask<bool> MoveNextAsync() => ValueTask.FromResult(inner.MoveNext());

        public ValueTask DisposeAsync()
        {
            inner.Dispose();
            return ValueTask.CompletedTask;
        }
    }

    private sealed class StripEfExtensionsVisitor : ExpressionVisitor
    {
        private static readonly StripEfExtensionsVisitor Instance = new();

        public static Expression Strip(Expression expression) => Instance.Visit(expression);

        protected override Expression VisitMethodCall(MethodCallExpression node)
        {
            if (node.Method.DeclaringType == typeof(EntityFrameworkQueryableExtensions) &&
                node.Method.Name is nameof(EntityFrameworkQueryableExtensions.AsNoTracking)
                    or nameof(EntityFrameworkQueryableExtensions.AsTracking) &&
                node.Arguments.Count == 1)
            {
                return Visit(node.Arguments[0]);
            }

            return base.VisitMethodCall(node);
        }
    }
}
