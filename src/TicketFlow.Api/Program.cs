using System.Diagnostics;
using System.Diagnostics.Metrics;
using OpenTelemetry.Logs;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;

var builder = WebApplication.CreateBuilder(args);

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

// Configuration OpenAPI pour la découverte des endpoints (DAST P19)
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Staging") || app.Environment.IsEnvironment("Preview"))
{
    app.MapOpenApi();
}

// ── T08 : Corrélation des traces & journaux d'audit ─────────────────────────────
app.Use(async (context, next) =>
{
    var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
    context.Response.Headers["X-Trace-Id"] = traceId;
    await next();
});

// ── Endpoint Prometheus /metrics (P24) ──────────────────────────────────────────
app.MapPrometheusScrapingEndpoint();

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
}).WithName("HealthCheck");

app.MapGet("/health/liveness", () =>
{
    healthCheckCounter.Add(1, new KeyValuePair<string, object?>("endpoint", "liveness"));
    return Results.Ok(new { status = "alive" });
}).WithName("LivenessCheck");

app.MapGet("/health/readiness", () =>
{
    healthCheckCounter.Add(1, new KeyValuePair<string, object?>("endpoint", "readiness"));
    return Results.Ok(new { status = "ready" });
}).WithName("ReadinessCheck");

// DEMO VULN (P27): Unauthenticated /admin endpoint (triggers Semgrep BFLA rule T09)
app.MapGet("/admin/users", () => Results.Ok(new { users = new[] { "admin" } })).AllowAnonymous();

app.Run();
