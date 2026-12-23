namespace TicketFlow.Application.Ai;

using TicketFlow.Domain.Common;

/// <summary>
/// Server-side command for UC10 Assistant queries (DEV-25).
/// <see cref="AuthenticatedUserId"/> MUST come strictly from <c>ICurrentUser.UserId</c> (validated JWT).
/// </summary>
public sealed record AskAssistantCommand(string AuthenticatedUserId, string Message);

/// <summary>
/// Explicit output DTO returned by UC10 Assistant (DEV-25).
/// Exposes readable text plus grounded citations and executed read-only tool names.
/// </summary>
public sealed record AssistantReplyDto(
    string Answer,
    IReadOnlyList<string> Citations,
    IReadOnlyList<string> ExecutedTools,
    bool UsedAi);

/// <summary>
/// UC10 Assistant application service: public RAG + read-only JWT-scoped tools via <c>ILlmGateway</c> (DEV-25).
/// </summary>
public interface IAssistantService
{
    Task<Result<AssistantReplyDto>> AskAsync(AskAssistantCommand command, CancellationToken ct = default);
}
