namespace TicketFlow.Api.Middleware;

using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Middleware d'idempotence obligatoire sur les écritures financières (DEV-06 / T03).
/// Exige l'en-tête Idempotency-Key (sinon 400 ProblemDetails) et s'appuie sur IIdempotencyStore (Valkey).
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

        var cacheKey = $"{context.Request.Path}:{keyValues.ToString().Trim()}";
        var cachedJson = await idempotencyStore.GetStoredResponseAsync(cacheKey, context.RequestAborted);
        if (!string.IsNullOrEmpty(cachedJson))
        {
            context.Response.StatusCode = StatusCodes.Status200OK;
            context.Response.ContentType = "application/json";
            await context.Response.WriteAsync(cachedJson, context.RequestAborted);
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
                var responseBody = Encoding.UTF8.GetString(buffer.ToArray());
                await idempotencyStore.SaveResponseAsync(cacheKey, responseBody, KeyTtl, context.RequestAborted);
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
}
