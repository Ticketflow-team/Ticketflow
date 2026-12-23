using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using TicketFlow.Api.Middleware;
using TicketFlow.Api.Modules;
using TicketFlow.Infrastructure.Ai;
using TicketFlow.Infrastructure.Audit;
using TicketFlow.Infrastructure.Cache;
using TicketFlow.Infrastructure.Payments;
using TicketFlow.Infrastructure.Persistence;
using TicketFlow.Infrastructure.Secrets;
using TicketFlow.Infrastructure.Ticketing;

var builder = WebApplication.CreateBuilder(args);

// ── DEV-04 : Azure Key Vault via Managed Identity (zéro secret en code — T12/T20) ──
builder.Configuration.AddAzureKeyVaultSecrets(builder.Configuration["KEYVAULT_URI"]);

const string serviceName = "TicketFlow.Api";
const string serviceVersion = "1.0.0";

// ── P24 & T08 : Observabilité OpenTelemetry (Traces, Métriques, Logs corrélés) ──
var securityMeter = new Meter("TicketFlow.Security", serviceVersion);
var healthCheckCounter = securityMeter.CreateCounter<long>(
    "ticketflow.health.checks",
    description: "Number of health check probes executed");

var otlpEndpoint = builder.Configuration["OTEL_EXPORTER_OTLP_ENDPOINT"];

builder.Logging.AddJsonConsole(options =>
{
    options.IncludeScopes = true;
    options.TimestampFormat = "yyyy-MM-ddTHH:mm:ss.fffZ";
    options.UseUtcTimestamp = true;
});

builder.Services.AddOpenTelemetry()
    .ConfigureResource(resource => resource
        .AddService(serviceName: serviceName, serviceVersion: serviceVersion)
        .AddAttributes(new Dictionary<string, object>
        {
            ["deployment.environment"] = builder.Environment.EnvironmentName
        }))
    .WithTracing(tracing =>
    {
        tracing
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation();

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            tracing.AddOtlpExporter();
        }
    })
    .WithMetrics(metrics =>
    {
        metrics
            .AddAspNetCoreInstrumentation()
            .AddHttpClientInstrumentation()
            .AddMeter("TicketFlow.Security")
            .AddPrometheusExporter();

        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            metrics.AddOtlpExporter();
        }
    })
    .WithLogging(logging =>
    {
        if (!string.IsNullOrWhiteSpace(otlpEndpoint))
        {
            logging.AddOtlpExporter();
        }
    });

// ── DEV-02 : Persistance EF Core + PostgreSQL 16 ────────────────────────────────
// Chaine de connexion lue depuis l'environnement (ConnectionStrings:Default) — en staging/prod
// via Azure Key Vault (Managed Identity), jamais commitee. Enregistrement conditionnel tant que
// l'app reste un squelette : /health ne doit pas dependre de la base.
var dbConnectionString = builder.Configuration.GetConnectionString("Default");
if (!string.IsNullOrWhiteSpace(dbConnectionString))
{
    builder.Services.AddPersistence(dbConnectionString);
}

// ── DEV-03 : Cache Valkey (idempotence, rate-limit, denylist jti) ───────────────
// Chaine de connexion Valkey depuis l'environnement (ConnectionStrings:Cache). Enregistrement
// conditionnel, comme la persistance : /health ne doit pas dependre du cache.
var cacheConnectionString = builder.Configuration.GetConnectionString("Cache");
if (!string.IsNullOrWhiteSpace(cacheConnectionString))
{
    builder.Services.AddCache(cacheConnectionString);
}

// ── DEV-06 : ProblemDetails RFC 9457 (fail-closed) & OpenAPI ────────────────────
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi();

// ── DEV-07 : Identity (Keycloak OIDC/PKCE options, ICurrentUser) ────────────────
builder.Services.AddIdentityModule(builder.Configuration);

// ── Profil client détaillé (« Mon compte ») : GET/PUT /api/me/profile (ClientOnly) ──
builder.Services.AddProfileModule();

// ── DEV-12 : Catalogue public (recherche/détail d'événements, UC2) ──────────────
builder.Services.AddCatalogModule();

// ── DEV-14 : Commandes (panier + montant recalculé serveur, UC3) ────────────────
builder.Services.AddOrderingModule();

// ── DEV-16/17 : Passerelle de paiement (Stripe test si clé configurée, sinon fake) ─
builder.Services.AddPayments(
    builder.Configuration["Stripe:SecretKey"],
    builder.Configuration["Stripe:WebhookSecret"]);

// ── DEV-17 : Webhook PSP (vérification HMAC + dédup + réconciliation) ────────────
builder.Services.AddWebhooksModule();

// ── DEV-19 : Signature QR Ed25519 crypto-agile (clé via config/Key Vault) ────────
builder.Services.AddTicketingInfrastructure(builder.Configuration);

// ── DEV-20 : Billets & validation QR rotatif (UC5, UC6 / T25) ───────────────────
builder.Services.AddTicketingModule();

// ── DEV-21 : Back-office (remboursement admin, UC8) ─────────────────────────────
builder.Services.AddAdminModule();

// ── DEV-22 : Journal d'audit chaîné par hash (IAuditLog + IAuditChainVerifier, UC8) ─
builder.Services.AddAuditInfrastructure();

// ── DEV-23 : Passerelle LLM sécurisée (Presidio + Gemini API + JSON Schema + Circuit Breaker) ─
builder.Services.AddAiInfrastructure(builder.Configuration);

// ── Chatbot d'assistance client (purpose assistant-answer, lecture seule, ancré) ────────────
builder.Services.AddAssistantModule();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Staging") || app.Environment.IsEnvironment("Preview"))
{
    app.MapOpenApi();
}

// ── DEV : jeu de démonstration (événements vitrine en base → parcours d'achat sandbox réel) ──
// Idempotent et strictement limité à Development ; ne touche jamais une base de production.
if (app.Environment.IsDevelopment())
{
    await using var seedScope = app.Services.CreateAsyncScope();
    var seedDb = seedScope.ServiceProvider.GetRequiredService<AppDbContext>();
    await DevShowcaseSeeder.SeedAsync(seedDb);
}

// ── T08 & DEV-06 : Corrélation, Fail-Closed ProblemDetails & Idempotence ─────────
app.Use(async (context, next) =>
{
    var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    context.Response.Headers["X-Trace-Id"] = traceId;
    await next();
});
app.UseMiddleware<FailClosedExceptionMiddleware>();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<RateLimitingMiddleware>();
app.UseMiddleware<IdempotencyKeyMiddleware>();

// ── Endpoint Prometheus /metrics (P24) ──────────────────────────────────────────
app.MapPrometheusScrapingEndpoint().AllowAnonymous();

// ── DEV-07 : Endpoints d'identité (/api/auth/*, /api/me) ────────────────────────
app.MapIdentityModule();

// ── Profil client « Mon compte » (/api/me/profile, ClientOnly) ───────────────────
app.MapProfileModule();

// ── DEV-12 : Endpoints catalogue public (/api/events, /api/events/{id}) ──────────
app.MapCatalogModule();

// ── DEV-14 : Endpoints commandes (/api/orders) ──────────────────────────────────
app.MapOrderingModule();
app.MapWebhooksModule();

// ── DEV-20 : Endpoints billets & validation QR (/api/tickets/*) ─────────────────
app.MapTicketingModule();

// ── DEV-21 : Endpoints back-office (/api/admin/orders/{id}/refund, AdminOnly) ────
app.MapAdminModule();

// ── DEV-24 : Endpoints anti-fraude UC9 (/api/admin/fraud/*, AdminOnly) ───────────
app.MapFraudModule();

// ── Chatbot d'assistance client (/api/assistant/ask, public, lecture seule) ──────
app.MapAssistantModule();

// ── Endpoints de santé (readiness/liveness) — P1, P12 & P18 ───────────────────
app.MapGet("/health", () =>
{
    healthCheckCounter.Add(1, new KeyValuePair<string, object?>("endpoint", "health"));
    return Results.Ok(new
    {
        status = "ok",
        environment = app.Environment.EnvironmentName,
        traceId = Activity.Current?.TraceId.ToString()
    });
}).AllowAnonymous().WithName("HealthCheck");

app.MapGet("/health/liveness", () =>
{
    healthCheckCounter.Add(1, new KeyValuePair<string, object?>("endpoint", "liveness"));
    return Results.Ok(new { status = "alive" });
}).AllowAnonymous().WithName("LivenessCheck");

app.MapGet("/health/readiness", () =>
{
    healthCheckCounter.Add(1, new KeyValuePair<string, object?>("endpoint", "readiness"));
    return Results.Ok(new { status = "ready" });
}).AllowAnonymous().WithName("ReadinessCheck");

app.Run();
