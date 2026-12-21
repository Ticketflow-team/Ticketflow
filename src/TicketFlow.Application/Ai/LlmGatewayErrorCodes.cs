namespace TicketFlow.Application.Ai;

/// <summary>
/// Non-leaky, fail-closed reason codes returned in <c>LlmResult&lt;T&gt;.RawExplanation</c>
/// when the LLM gateway blocks or fails a request (DEV-23 / T26-T30).
/// </summary>
public static class LlmGatewayErrorCodes
{
    public const string InvalidRequest = "llm_invalid_request";
    public const string PurposeNotAllowed = "llm_purpose_not_allowed";
    public const string InputTooLarge = "llm_input_too_large";
    public const string QuotaExceeded = "llm_quota_exceeded";
    public const string RedactionFailed = "llm_redaction_failed";
    public const string ModelNotPinned = "llm_model_not_pinned";
    public const string CircuitOpen = "llm_circuit_open";
    public const string ProviderTimeout = "llm_provider_timeout";
    public const string ProviderUnavailable = "llm_provider_unavailable";
    public const string OutputSchemaInvalid = "llm_output_schema_invalid";
    public const string OutputUnsafe = "llm_output_unsafe";
}
