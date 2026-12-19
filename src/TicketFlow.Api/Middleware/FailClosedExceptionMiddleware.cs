namespace TicketFlow.Api.Middleware;

using System.Diagnostics;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Middleware global fail-closed (DEV-06 / OWASP A10).
/// Intercepte toute exception non gérée et renvoie un ProblemDetails RFC 9457
/// sans jamais exposer de stack trace ni de détails internes au client.
/// </summary>
public sealed class FailClosedExceptionMiddleware
{
    private static readonly Action<ILogger, string, Exception?> LogUnhandledException =
        LoggerMessage.Define<string>(
            LogLevel.Error,
            new EventId(5000, nameof(FailClosedExceptionMiddleware)),
            "Unhandled exception intercepted by FailClosedExceptionMiddleware (TraceId={TraceId}).");

    private readonly RequestDelegate _next;
    private readonly ILogger<FailClosedExceptionMiddleware> _logger;

    public FailClosedExceptionMiddleware(
        RequestDelegate next,
        ILogger<FailClosedExceptionMiddleware> logger)
    {
        ArgumentNullException.ThrowIfNull(next);
        ArgumentNullException.ThrowIfNull(logger);
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        try
        {
            await _next(context);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            var traceId = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier;
            LogUnhandledException(_logger, traceId, ex);

            if (context.Response.HasStarted)
            {
                throw;
            }

            context.Response.Clear();
            context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            context.Response.ContentType = "application/problem+json";

            var problem = new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Type = "https://tools.ietf.org/html/rfc9457",
                Instance = context.Request.Path
            };
            problem.Extensions["traceId"] = traceId;

            await JsonSerializer.SerializeAsync(context.Response.Body, problem, cancellationToken: context.RequestAborted);
        }
    }
}
