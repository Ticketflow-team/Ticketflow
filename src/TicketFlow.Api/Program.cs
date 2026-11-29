var builder = WebApplication.CreateBuilder(args);

// Configuration OpenAPI pour la découverte des endpoints (DAST P19)
builder.Services.AddOpenApi();

var app = builder.Build();

if (app.Environment.IsDevelopment() || app.Environment.IsEnvironment("Staging") || app.Environment.IsEnvironment("Preview"))
{
    app.MapOpenApi();
}

// ── Endpoints de santé (readiness/liveness) — P1, P12 & P18 ───────────────────
app.MapGet("/health", () => Results.Ok(new { status = "ok", environment = app.Environment.EnvironmentName }))
   .WithName("HealthCheck");

app.MapGet("/health/liveness", () => Results.Ok(new { status = "alive" }))
   .WithName("LivenessCheck");

app.MapGet("/health/readiness", () => Results.Ok(new { status = "ready" }))
   .WithName("ReadinessCheck");

app.Run();
