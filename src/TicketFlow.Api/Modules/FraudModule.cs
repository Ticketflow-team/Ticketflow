namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Ai;
using TicketFlow.Application.Identity;

/// <summary>
/// Explicit input DTO for admin-triggered UC9 anti-fraud assessment (DEV-24).
/// Raw network/device/payment identifiers are pseudonymized server-side before graph or LLM use (T27).
/// </summary>
public sealed record AssessOrderFraudRequestDto(
    Guid OrderId,
    string BuyerId,
    int TicketQuantity,
    long AmountCents,
    int OrdersInLastMinute,
    int AccountAgeMinutes,
    double IpRiskIndex,
    string? RawIpAddress = null,
    string? RawDeviceFingerprint = null,
    string? RawPaymentFingerprint = null,
    string? BehaviorNote = null);

/// <summary>
/// Tranche verticale Anti-Fraude (UC9 / DEV-24, owner D) — évaluation et consultation
/// des scores de fraude déterministes avec explication IA encadrée.
/// Toutes les routes <c>/api/admin/fraud/*</c> exigent strictement <see cref="AuthorizationPolicies.AdminOnly"/>
/// (zéro <c>AllowAnonymous</c>, anti-BFLA T05 / T09).
/// </summary>
public static class FraudModule
{
    public static IEndpointRouteBuilder MapFraudModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /api/admin/fraud/assess → 200 FraudAssessmentDto (AdminOnly ; règles + graphe décident, LLM explique).
        app.MapPost("/api/admin/fraud/assess", async (
            AssessOrderFraudRequestDto dto,
            HttpContext http,
            IFraudAssessmentService fraudService,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            var command = new AssessOrderFraudCommand(
                OrderId: dto.OrderId,
                BuyerId: dto.BuyerId,
                TicketQuantity: dto.TicketQuantity,
                AmountCents: dto.AmountCents,
                OrdersInLastMinute: dto.OrdersInLastMinute,
                AccountAgeMinutes: dto.AccountAgeMinutes,
                IpRiskIndex: dto.IpRiskIndex,
                RawIpAddress: dto.RawIpAddress,
                RawDeviceFingerprint: dto.RawDeviceFingerprint,
                RawPaymentFingerprint: dto.RawPaymentFingerprint,
                BehaviorNote: dto.BehaviorNote,
                PersistResult: true);

            var result = await fraudService.AssessAsync(command, ct);
            if (result.IsFailure)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: result.ErrorCode ?? "FRAUD_ASSESSMENT_ERROR",
                    detail: result.Error,
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok(result.Value);
        })
        .RequireAuthorization(AuthorizationPolicies.AdminOnly)
        .WithTags("Fraud")
        .WithName("AssessOrderFraud");

        // GET /api/admin/fraud/orders/{orderId} → 200 FraudScoreSummaryDto ou 404 (AdminOnly).
        app.MapGet("/api/admin/fraud/orders/{orderId:guid}", async (
            Guid orderId,
            HttpContext http,
            IFraudAssessmentService fraudService,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            var summary = await fraudService.GetScoreAsync(orderId, ct);
            if (summary is null)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "FRAUD_SCORE_NOT_FOUND",
                    detail: "No fraud assessment exists for the requested order.",
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok(summary);
        })
        .RequireAuthorization(AuthorizationPolicies.AdminOnly)
        .WithTags("Fraud")
        .WithName("GetOrderFraudScore");

        return app;
    }
}
