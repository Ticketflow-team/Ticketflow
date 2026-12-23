namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ai;
using TicketFlow.Application.Catalog;

/// <summary>Entrée du chatbot d'assistance client (question en texte libre).</summary>
public sealed record AssistantAskRequestDto(string Message);

/// <summary>
/// Tranche verticale Assistant (chatbot client) : expose <c>POST /api/assistant/ask</c>.
/// Route PUBLIQUE (<c>AllowAnonymous</c>) — le visiteur peut poser des questions générales ;
/// si un jeton est présent, le handler enrichit le contexte avec les commandes de l'utilisateur
/// (scopées <c>UserId</c>, anti-BOLA). L'assistant est en LECTURE SEULE et passe par la
/// passerelle LLM sécurisée DEV-23 (purpose allowlisté, redaction PII, schéma strict, quota).
/// </summary>
public static class AssistantModule
{
    public static IServiceCollection AddAssistantModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<IAssistantService>(sp => new AskAssistantHandler(
            sp.GetRequiredService<ILlmGateway>(),
            sp.GetService<ICatalogQueries>(),
            sp.GetService<IAppDbContext>(),
            sp.GetService<ICurrentUser>()));

        return services;
    }

    public static IEndpointRouteBuilder MapAssistantModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // POST /api/assistant/ask → 200 AssistantAnswerDto. Public ; jamais de donnée d'autrui.
        app.MapPost("/api/assistant/ask", async (
            AssistantAskRequestDto dto,
            HttpContext http,
            IAssistantService assistant,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            var result = await assistant.AskAsync(new AskAssistantQuery(dto?.Message ?? string.Empty), ct);
            if (result.IsFailure)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: result.ErrorCode ?? "ASSISTANT_ERROR",
                    detail: result.Error,
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok(result.Value);
        })
        .AllowAnonymous()
        .WithTags("Assistant")
        .WithName("AskAssistant");

        return app;
    }
}
