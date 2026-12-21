namespace TicketFlow.Application.Ai;

/// <summary>
/// Server-side security &amp; behavioral policy bound to an allowlisted LLM <see cref="Purpose"/>.
/// Callers never supply system prompts or token budgets directly (OWASP LLM01 / LLM06 / LLM10).
/// </summary>
public sealed record LlmPurposePolicy(
    string Purpose,
    string SystemPrompt,
    LlmJsonSchema ResponseSchema,
    int MaxInputChars = 4000,
    int MaxContextChars = 8000,
    int MaxOutputTokens = 512,
    double Temperature = 0.0,
    int QuotaPerWindow = 20,
    TimeSpan? QuotaWindow = null)
{
    public TimeSpan EffectiveQuotaWindow => QuotaWindow ?? TimeSpan.FromMinutes(1);
}
