namespace TicketFlow.Application.Abstractions;

public interface ILlmGateway
{
    Task<LlmResult<T>> AskAsync<T>(LlmRequest request, CancellationToken ct = default);
}

public sealed record LlmRequest(string Purpose, string UserText, object? Context);

public sealed record LlmResult<T>(bool Ok, T? Value, string? RawExplanation);
