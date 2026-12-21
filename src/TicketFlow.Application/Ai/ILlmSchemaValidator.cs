namespace TicketFlow.Application.Ai;

/// <summary>
/// Outcome of Layer 5 strict JSON schema &amp; output safety validation (T26 / T29 / OWASP LLM05).
/// </summary>
public sealed record LlmSchemaValidationResult(bool Valid, string? FailureReason = null)
{
    public static LlmSchemaValidationResult Success { get; } = new(true);

    public static LlmSchemaValidationResult Failed(string reason) => new(false, reason);
}

/// <summary>
/// Validates raw LLM output against a strict <see cref="LlmJsonSchema"/> and output leak rules.
/// </summary>
public interface ILlmSchemaValidator
{
    LlmSchemaValidationResult Validate(
        string rawJson,
        LlmJsonSchema schema,
        string? forbiddenDelimiterNonce = null);
}
