namespace TicketFlow.Application.Ai;

/// <summary>
/// Closed allowlist of TicketFlow AI purposes (DEV-23 / Block J — OWASP LLM06).
/// Callers must pass one of these server-owned purpose identifiers; arbitrary prompts are rejected.
/// </summary>
public static class LlmPurposes
{
    public const string FraudExplanation = "fraud-explanation";
    public const string AssistantAnswer = "assistant-answer";
    public const string EventRecommendations = "event-recommendations";
    public const string SmartPricing = "smart-pricing";
}
