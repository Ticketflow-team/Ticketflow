namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Application.Identity;
using TicketFlow.Application.Ordering;

/// <summary>
/// Tranche verticale Commandes (UC3 / DEV-14, owner A) — création de commande avec montant
/// recalculé serveur (T01 / T02) et consultation de ses propres commandes (T08).
/// Idempotence déjà exigée en amont par <c>IdempotencyKeyMiddleware</c> (DEV-06).
/// </summary>
public static class OrderingModule
{
    public static IServiceCollection AddOrderingModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ICreateOrderHandler, CreateOrderHandler>();
        services.AddScoped<IOrderQueries, OrderQueries>();
        return services;
    }

    public static IEndpointRouteBuilder MapOrderingModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /api/orders → 201 OrderDto (ClientOnly ; montant 100 % serveur).
        app.MapPost("/api/orders", async (
            CreateOrderDto dto,
            HttpContext http,
            ICurrentUser currentUser,
            ICreateOrderHandler handler,
            CancellationToken ct) =>
        {
            var buyerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(buyerId))
            {
                return Results.Unauthorized();
            }

            // L'Idempotency-Key est déjà exigée par le middleware (400 si absente) ; on la relit
            // pour la persister sur la commande (index unique = 2e rempart anti-doublon).
            var idempotencyKey = http.Request.Headers["Idempotency-Key"].ToString();
            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                idempotencyKey = Guid.NewGuid().ToString("N");
            }

            var command = new CreateOrderCommand(buyerId, dto.EventId, dto.Items, idempotencyKey);
            var result = await handler.HandleAsync(command, ct);

            if (result.IsFailure)
            {
                return OrderProblem(result.ErrorCode, result.Error, http.Request.Path);
            }

            return Results.Created($"/api/orders/{result.Value!.Id}", result.Value);
        })
        .RequireAuthorization(AuthorizationPolicies.ClientOnly)
        .WithTags("Orders")
        .WithName("CreateOrder");

        // GET /api/orders → 200 [OrderDto] (les miennes).
        app.MapGet("/api/orders", async (
            ICurrentUser currentUser,
            IOrderQueries queries,
            CancellationToken ct) =>
        {
            var buyerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(buyerId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await queries.GetMyOrdersAsync(buyerId, ct));
        })
        .RequireAuthorization(AuthorizationPolicies.ClientOnly)
        .WithTags("Orders")
        .WithName("GetMyOrders");

        return app;
    }

    // Mappe les codes d'erreur métier vers un statut HTTP + ProblemDetails RFC 9457 (fail-closed).
    private static IResult OrderProblem(string? errorCode, string? detail, PathString path)
    {
        var status = errorCode switch
        {
            "EVENT_NOT_AVAILABLE" or "TICKET_TYPE_NOT_FOUND" => StatusCodes.Status404NotFound,
            "INSUFFICIENT_INVENTORY" or "DUPLICATE_ORDER" => StatusCodes.Status409Conflict,
            "PAYMENT_GATEWAY_ERROR" => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest,
        };

        return Results.Problem(
            statusCode: status,
            title: errorCode ?? "ORDER_ERROR",
            detail: detail,
            type: "https://tools.ietf.org/html/rfc9457",
            instance: path);
    }
}
