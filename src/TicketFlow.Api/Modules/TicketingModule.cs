namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Application.Identity;
using TicketFlow.Application.Ticketing;

/// <summary>
/// Tranche verticale Billets &amp; Contrôle (UC5, UC6 / DEV-20, owner D) :
/// consultation des billets du client, génération du jeton QR rotatif Ed25519 (anti-BOLA T04/T08)
/// et validation anti-double-scan / anti-rejeu réservée au rôle Contrôleur (T25).
/// </summary>
public static class TicketingModule
{
    public static IServiceCollection AddTicketingModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ITicketIssuer, TicketIssuer>();
        services.AddScoped<ITicketQueries, TicketQueries>();
        services.AddScoped<IIssueTicketQrHandler, IssueTicketQrHandler>();
        services.AddScoped<IValidateTicketHandler, ValidateTicketHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapTicketingModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var tickets = app.MapGroup("/api/tickets").WithTags("Ticketing");

        // GET /api/tickets → 200 [TicketDto] (uniquement les billets du client authentifié).
        tickets.MapGet("/", async (
            ICurrentUser currentUser,
            ITicketQueries queries,
            CancellationToken ct) =>
        {
            var ownerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await queries.GetMyTicketsAsync(ownerId, ct));
        })
        .RequireAuthorization(AuthorizationPolicies.ClientOnly)
        .WithName("GetMyTickets");

        // GET /api/tickets/{id} → 200 TicketDto / 404 (scoppé au propriétaire, anti-BOLA).
        tickets.MapGet("/{id:guid}", async (
            Guid id,
            ICurrentUser currentUser,
            ITicketQueries queries,
            CancellationToken ct) =>
        {
            var ownerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return Results.Unauthorized();
            }

            var ticket = await queries.GetMyTicketAsync(id, ownerId, ct);
            return ticket is null ? Results.NotFound() : Results.Ok(ticket);
        })
        .RequireAuthorization(AuthorizationPolicies.ClientOnly)
        .WithName("GetMyTicketById");

        // GET /api/tickets/{id}/qr → 200 QrTokenDto (fenêtre 30 s, no-store) / 403 / 404 / 409.
        tickets.MapGet("/{id:guid}/qr", async (
            Guid id,
            HttpContext http,
            ICurrentUser currentUser,
            IIssueTicketQrHandler handler,
            CancellationToken ct) =>
        {
            var ownerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(ownerId))
            {
                return Results.Unauthorized();
            }

            http.Response.Headers.CacheControl = "no-store";
            http.Response.Headers.Pragma = "no-cache";

            var result = await handler.HandleAsync(id, ownerId, ct);
            if (result.IsFailure)
            {
                return TicketProblem(result.ErrorCode, result.Error, http.Request.Path);
            }

            return Results.Ok(result.Value);
        })
        .RequireAuthorization(AuthorizationPolicies.ClientOnly)
        .WithName("IssueTicketQr");

        // POST /api/tickets/validate → 200 TicketValidationResultDto (ControllerOnly, anti-rejeu / anti-double-scan T25).
        tickets.MapPost("/validate", async (
            ValidateTicketDto dto,
            HttpContext http,
            ICurrentUser currentUser,
            IValidateTicketHandler handler,
            CancellationToken ct) =>
        {
            var controllerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(controllerId))
            {
                return Results.Unauthorized();
            }

            http.Response.Headers.CacheControl = "no-store";

            var validation = await handler.HandleAsync(dto.Token, controllerId, ct);
            return Results.Ok(validation);
        })
        .RequireAuthorization(AuthorizationPolicies.ControllerOnly)
        .WithName("ValidateTicket");

        return app;
    }

    private static IResult TicketProblem(string? errorCode, string? detail, PathString path)
    {
        var status = errorCode switch
        {
            "UNAUTHORIZED" => StatusCodes.Status401Unauthorized,
            "TICKET_FORBIDDEN" => StatusCodes.Status403Forbidden,
            "TICKET_NOT_FOUND" => StatusCodes.Status404NotFound,
            "TICKET_ALREADY_USED" or "TICKET_CANCELLED" => StatusCodes.Status409Conflict,
            _ => StatusCodes.Status400BadRequest,
        };

        return Results.Problem(
            statusCode: status,
            title: errorCode ?? "TICKET_ERROR",
            detail: detail,
            type: "https://tools.ietf.org/html/rfc9457",
            instance: path);
    }
}
