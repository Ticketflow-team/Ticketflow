namespace TicketFlow.Api.Middleware;

using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TicketFlow.Application.Abstractions;
using TicketFlow.Infrastructure.Identity;

/// <summary>
/// Middleware d'idempotence obligatoire sur les écritures financières (DEV-06 / T03 ; durci DEV-15).
/// Exige l'en-tête Idempotency-Key (sinon 400 ProblemDetails) et s'appuie sur IIdempotencyStore (Valkey).
/// DEV-15 : la clé de cache est scoppée par utilisateur (anti-fuite inter-clients) et le rejeu
/// restitue le code HTTP d'origine (ex. 201).
/// </summary>
public sealed class IdempotencyKeyMiddleware
{
    public const string HeaderName = "Idempotency-Key";
    private static readonly TimeSpan KeyTtl = TimeSpan.FromHours(24);

    private readonly RequestDelegate _next;

    public IdempotencyKeyMiddleware(RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        if (!IsFinancialWrite(context.Request))
        {
            await _next(context);
            return;
        }

        if (!context.Request.Headers.TryGetValue(HeaderName, out var keyValues) ||
            string.IsNullOrWhiteSpace(keyValues.ToString()))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Missing required Idempotency-Key header.",
                Detail = $"Financial write endpoints require a non-empty '{HeaderName}' header.",
                Type = "https://tools.ietf.org/html/rfc9457",
                Instance = context.Request.Path
            };

            await JsonSerializer.SerializeAsync(context.Response.Body, problem, cancellationToken: context.RequestAborted);
            return;
        }

        var idempotencyStore = context.RequestServices.GetService<IIdempotencyStore>();
        if (idempotencyStore is null)
        {
            await _next(context);
            return;
        }

        // DEV-15 : scope de la clé par utilisateur authentifié — empêche qu'un client rejoue la
        // réponse en cache d'un AUTRE client ayant utilisé la même Idempotency-Key (fuite inter-clients).
        var userId = KeycloakClaimsExtractor.ExtractUserId(context.User) ?? "anonymous";
        var cacheKey = $"{userId}:{context.Request.Path}:{keyValues.ToString().Trim()}";

        var cachedJson = await idempotencyStore.GetStoredResponseAsync(cacheKey, context.RequestAborted);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            // DEV-15 : rejeu — on restitue le code HTTP d'origine (ex. 201), pas un 200 fixe.
            var cached = JsonSerializer.Deserialize<CachedResponse>(cachedJson);
            context.Response.StatusCode = cached?.Status ?? StatusCodes.Status200OK;
            context.Response.ContentType = "application/json";
            context.Response.Headers["Idempotent-Replayed"] = "true";
            await context.Response.WriteAsync(cached?.Body ?? string.Empty, context.RequestAborted);
            return;
        }

        var acquired = await idempotencyStore.TryBeginAsync(cacheKey, KeyTtl, context.RequestAborted);
        if (!acquired)
        {
            context.Response.StatusCode = StatusCodes.Status409Conflict;
            context.Response.ContentType = "application/problem+json";

            var conflict = new ProblemDetails
            {
                Status = StatusCodes.Status409Conflict,
                Title = "Duplicate request in progress.",
                Type = "https://tools.ietf.org/html/rfc9457",
                Instance = context.Request.Path
            };

            await JsonSerializer.SerializeAsync(context.Response.Body, conflict, cancellationToken: context.RequestAborted);
            return;
        }

        var originalBody = context.Response.Body;
        using var buffer = new MemoryStream();
        context.Response.Body = buffer;

        try
        {
            await _next(context);

            buffer.Position = 0;
            if (context.Response.StatusCode is >= 200 and < 300)
            {
                // DEV-15 : on mémorise le code HTTP + le corps pour pouvoir rejouer à l'identique.
                var responseBody = Encoding.UTF8.GetString(buffer.ToArray());
                var envelope = JsonSerializer.Serialize(new CachedResponse(context.Response.StatusCode, responseBody));
                await idempotencyStore.SaveResponseAsync(cacheKey, envelope, KeyTtl, context.RequestAborted);
            }

            buffer.Position = 0;
            await buffer.CopyToAsync(originalBody, context.RequestAborted);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    private static bool IsFinancialWrite(HttpRequest request)
    {
        if (!HttpMethods.IsPost(request.Method))
        {
            return false;
        }

        var path = request.Path.Value ?? string.Empty;
        return path.Equals("/api/orders", StringComparison.OrdinalIgnoreCase) ||
               path.EndsWith("/refund", StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>Réponse mémorisée pour le rejeu idempotent (DEV-15) : code HTTP + corps JSON.</summary>
    private sealed record CachedResponse(int Status, string Body);
}
