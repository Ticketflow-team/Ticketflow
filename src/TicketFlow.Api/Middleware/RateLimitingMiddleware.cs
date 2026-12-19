namespace TicketFlow.Api.Middleware;

using System.Globalization;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Distributed rate-limiting middleware backed by Valkey <see cref="IRateLimiter"/> (DEV-10 / T06).
/// Applies stricter quotas on authentication endpoints and enforces limits per IP and per account (<c>sub</c>).
/// </summary>
public sealed class RateLimitingMiddleware
{
    private const int AuthIpLimit = 20;
    private const int ApiIpLimit = 120;
    private const int ApiUserLimit = 60;
    private static readonly TimeSpan Window = TimeSpan.FromMinutes(1);

    private readonly RequestDelegate _next;

    public RateLimitingMiddleware(RequestDelegate next)
    {
        ArgumentNullException.ThrowIfNull(next);
        _next = next;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var path = context.Request.Path.Value ?? string.Empty;
        if (!path.StartsWith("/api", StringComparison.OrdinalIgnoreCase))
        {
            await _next(context);
            return;
        }

        var rateLimiter = context.RequestServices.GetService<IRateLimiter>();
        if (rateLimiter is null)
        {
            await _next(context);
            return;
        }

        var isAuthEndpoint = path.StartsWith("/api/auth", StringComparison.OrdinalIgnoreCase);
        var clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";
        var ipBucket = isAuthEndpoint ? $"auth:ip:{clientIp}" : $"api:ip:{clientIp}";
        var ipLimit = isAuthEndpoint ? AuthIpLimit : ApiIpLimit;

        var ipResult = await rateLimiter.TryAcquireAsync(ipBucket, ipLimit, Window, context.RequestAborted);
        if (!ipResult.Allowed)
        {
            await WriteTooManyRequestsAsync(context, ipResult.Window);
            return;
        }

        var currentUser = context.RequestServices.GetService<ICurrentUser>();
        if (!string.IsNullOrWhiteSpace(currentUser?.UserId))
        {
            var userBucket = $"api:sub:{currentUser.UserId}";
            var userResult = await rateLimiter.TryAcquireAsync(userBucket, ApiUserLimit, Window, context.RequestAborted);
            if (!userResult.Allowed)
            {
                await WriteTooManyRequestsAsync(context, userResult.Window);
                return;
            }
        }

        await _next(context);
    }

    private static async Task WriteTooManyRequestsAsync(HttpContext context, TimeSpan retryAfter)
    {
        context.Response.StatusCode = StatusCodes.Status429TooManyRequests;
        context.Response.ContentType = "application/problem+json";
        var retrySeconds = Math.Max(1, (int)Math.Ceiling(retryAfter.TotalSeconds));
        context.Response.Headers["Retry-After"] = retrySeconds.ToString(CultureInfo.InvariantCulture);

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status429TooManyRequests,
            Title = "Too many requests.",
            Detail = "Rate limit exceeded. Please retry later.",
            Type = "https://tools.ietf.org/html/rfc9457",
            Instance = context.Request.Path
        };

        await JsonSerializer.SerializeAsync(context.Response.Body, problem, cancellationToken: context.RequestAborted);
    }
}
