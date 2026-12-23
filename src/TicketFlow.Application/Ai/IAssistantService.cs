namespace TicketFlow.Application.Ai;

using TicketFlow.Domain.Common;

/// <summary>Question posée au chatbot d'assistance. Le serveur dérive seul le contexte et l'identité.</summary>
public sealed record AskAssistantQuery(string Message);

/// <summary>
/// Réponse de l'assistant exposée à l'API. <see cref="UsedAi"/> indique si le LLM a répondu
/// (false = repli déterministe lorsque la passerelle est indisponible).
/// </summary>
public sealed record AssistantAnswerDto(
    string Answer,
    IReadOnlyList<string> Suggestions,
    bool UsedAi);

/// <summary>
/// Assistant client (chatbot) en LECTURE SEULE : répond à partir d'un contexte ancré
/// (FAQ, événements publiés, commandes de l'utilisateur) via la passerelle LLM sécurisée DEV-23.
/// N'exécute jamais d'action métier (T05/T09 — <em>l'IA propose, le serveur décide</em>).
/// </summary>
public interface IAssistantService
{
    Task<Result<AssistantAnswerDto>> AskAsync(AskAssistantQuery query, CancellationToken ct = default);
}
