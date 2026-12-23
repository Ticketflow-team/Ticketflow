namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ai;
using TicketFlow.Application.Contracts;

/// <summary>
/// Tranche verticale Assistant IA (UC10 / DEV-25, owner D) — RAG sur données publiques
/// et outils strictement en lecture seule liés au jeton JWT de l'utilisateur courant (anti-BOLA T04).
/// </summary>
public static class AssistantModule
{
    public static IEndpointRouteBuilder MapAssistantModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /api/assistant/ask → 200 AssistantReplyDto (utilisateur authentifié ; outils lecture seule scoppés JWT).
        app.MapPost("/api/assistant/ask", async (
            AiAssistantRequestDto dto,
            HttpContext http,
            ICurrentUser currentUser,
            IAssistantService assistantService,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            // L'identité provient EXCLUSIVEMENT du jeton JWT validé (jamais du corps de la requête — T04).
            var userId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var result = await assistantService.AskAsync(
                new AskAssistantCommand(userId, dto.Message),
                ct);

            if (result.IsFailure)
            {
                var status = string.Equals(result.ErrorCode, "UNAUTHENTICATED", StringComparison.Ordinal)
                    ? StatusCodes.Status401Unauthorized
                    : StatusCodes.Status400BadRequest;

                return Results.Problem(
                    statusCode: status,
                    title: result.ErrorCode ?? "ASSISTANT_ERROR",
                    detail: result.Error,
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok(result.Value);
        })
        .RequireAuthorization()
        .WithTags("Assistant")
        .WithName("AskAssistant");

        return app;
    }
}
