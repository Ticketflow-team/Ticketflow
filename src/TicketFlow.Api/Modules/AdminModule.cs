namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Admin;
using TicketFlow.Application.Contracts;
using TicketFlow.Application.Identity;

/// <summary>
/// Tranche verticale Back-office (UC8 / DEV-21, owner A) — actions admin protégées par policy de rôle.
/// Le remboursement est une écriture financière : l'<c>Idempotency-Key</c> est déjà exigée en amont par
/// <c>IdempotencyKeyMiddleware</c> (chemin se terminant par <c>/refund</c>), et l'accès est restreint au rôle
/// <c>admin</c> via <see cref="AuthorizationPolicies.AdminOnly"/> (deny-by-default + moindre privilège, T05 / T09).
/// </summary>
public static class AdminModule
{
    public static IServiceCollection AddAdminModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<IRefundOrderHandler, RefundOrderHandler>();
        return services;
    }

    public static IEndpointRouteBuilder MapAdminModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /api/admin/orders/{orderId}/refund → 200 RefundResultDto (AdminOnly ; remboursement PSP idempotent).
        app.MapPost("/api/admin/orders/{orderId:guid}/refund", async (
            Guid orderId,
            RefundRequestDto dto,
            HttpContext http,
            IRefundOrderHandler handler,
            CancellationToken ct) =>
        {
            // L'Idempotency-Key est déjà exigée par le middleware (400 si absente) ; on la relit pour la
            // propager au PSP (anti-double-remboursement en cas de rejeu).
            var idempotencyKey = http.Request.Headers["Idempotency-Key"].ToString();
            if (string.IsNullOrWhiteSpace(idempotencyKey))
            {
                idempotencyKey = Guid.NewGuid().ToString("N");
            }

            var command = new RefundOrderCommand(orderId, dto.Reason, idempotencyKey);
            var result = await handler.HandleAsync(command, ct);

            if (result.IsFailure)
            {
                return RefundProblem(result.ErrorCode, result.Error, http.Request.Path);
            }

            return Results.Ok(result.Value);
        })
        .RequireAuthorization(AuthorizationPolicies.AdminOnly)
        .WithTags("Admin")
        .WithName("RefundOrder");

        return app;
    }

    // Mappe les codes d'erreur métier vers un statut HTTP + ProblemDetails RFC 9457 (fail-closed).
    private static IResult RefundProblem(string? errorCode, string? detail, PathString path)
    {
        var status = errorCode switch
        {
            "ORDER_NOT_FOUND" => StatusCodes.Status404NotFound,
            "INVALID_TRANSITION" => StatusCodes.Status409Conflict,
            "PAYMENT_GATEWAY_ERROR" => StatusCodes.Status502BadGateway,
            _ => StatusCodes.Status400BadRequest,
        };

        return Results.Problem(
            statusCode: status,
            title: errorCode ?? "REFUND_ERROR",
            detail: detail,
            type: "https://tools.ietf.org/html/rfc9457",
            instance: path);
    }
}
