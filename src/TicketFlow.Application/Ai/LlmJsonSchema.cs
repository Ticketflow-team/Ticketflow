namespace TicketFlow.Application.Ai;

/// <summary>
/// Allowed JSON value kinds for strict LLM output validation (DEV-23 / T29 / OWASP LLM05).
/// </summary>
public enum LlmJsonValueKind
{
    JsonObject,
    JsonString,
    JsonNumber,
    JsonInteger,
    JsonBoolean,
    JsonArray
}

/// <summary>
/// Validation constraints for a single property (or array item) inside an LLM JSON response.
/// </summary>
public sealed record LlmJsonPropertySchema(
    LlmJsonValueKind Kind,
    bool Required = true,
    double? Minimum = null,
    double? Maximum = null,
    int? MinLength = null,
    int? MaxLength = null,
    IReadOnlyList<string>? AllowedValues = null,
    LlmJsonPropertySchema? ItemSchema = null,
    int? MaxItems = null,
    LlmJsonSchema? NestedObject = null);

/// <summary>
/// Strict JSON object schema enforced on every LLM output before deserialization.
/// Defaults to fail-closed (<see cref="AllowAdditionalProperties"/> = false).
/// </summary>
public sealed record LlmJsonSchema(
    IReadOnlyDictionary<string, LlmJsonPropertySchema> Properties,
    bool AllowAdditionalProperties = false,
    int MaxPayloadBytes = 16 * 1024);
