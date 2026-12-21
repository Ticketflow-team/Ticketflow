namespace TicketFlow.Application.Ai;

/// <summary>
/// Provider-agnostic prompt envelope produced by the gateway after redaction and delimiter isolation.
/// </summary>
public sealed record LlmProviderPrompt(
    string Model,
    string SystemInstruction,
    string UserContent,
    double Temperature,
    int MaxOutputTokens);

/// <summary>
/// Raw transport response from an external LLM provider (e.g. Google Gemini API).
/// </summary>
public sealed record LlmProviderResponse(
    bool Ok,
    string? Content,
    int? StatusCode,
    bool IsTransientFailure,
    string? FailureReason = null);

/// <summary>
/// Outbound HTTPS client abstraction for external LLM inference (default: Google Gemini API).
/// </summary>
public interface ILlmProviderClient
{
    Task<LlmProviderResponse> CompleteAsync(LlmProviderPrompt prompt, CancellationToken ct = default);
}
