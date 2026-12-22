namespace TicketFlow.Application.Ai;

/// <summary>
/// Advisory narrative returned by the LLM for UC9 anti-fraud (DEV-24 / T26 / T28).
/// Notice that <c>Score</c> and <c>Decision</c> are intentionally ABSENT: the LLM can only
/// explain a verdict already locked by <c>DeterministicFraudRuleEngine</c>.
/// </summary>
public sealed record FraudExplanationAdvice(
    string Summary,
    IReadOnlyList<string> KeyRiskFactors,
    string RecommendedActionNote);

/// <summary>
/// Server-side <see cref="LlmPurposePolicy"/> for <see cref="LlmPurposes.FraudExplanation"/> (DEV-24 / UC9).
/// Registered automatically into DEV-23's <see cref="ILlmPurposeRegistry"/> allowlist.
/// </summary>
public static class FraudExplanationPolicy
{
    public static LlmPurposePolicy Create() => new(
        Purpose: LlmPurposes.FraudExplanation,
        SystemPrompt:
            "You are TicketFlow's anti-fraud explanation assistant for security analysts. " +
            "A deterministic server-side rule engine has ALREADY computed and locked the fraud score and final decision (ALLOW, CHALLENGE_MFA, or DENY). " +
            "Your ONLY job is to explain the provided metrics and triggered rules clearly and concisely in plain English. " +
            "You CANNOT change the score, override the decision, waive MFA, or approve payments. " +
            "Return ONLY a JSON object with exact keys: summary, keyRiskFactors (array of 1 to 5 short strings), and recommendedActionNote.",
        ResponseSchema: new LlmJsonSchema(
            Properties: new Dictionary<string, LlmJsonPropertySchema>(StringComparer.Ordinal)
            {
                ["summary"] = new(
                    LlmJsonValueKind.JsonString,
                    Required: true,
                    MinLength: 10,
                    MaxLength: 400),
                ["keyRiskFactors"] = new(
                    LlmJsonValueKind.JsonArray,
                    Required: true,
                    ItemSchema: new LlmJsonPropertySchema(
                        LlmJsonValueKind.JsonString,
                        Required: true,
                        MinLength: 2,
                        MaxLength: 100),
                    MaxItems: 5),
                ["recommendedActionNote"] = new(
                    LlmJsonValueKind.JsonString,
                    Required: true,
                    MinLength: 5,
                    MaxLength: 200)
            },
            AllowAdditionalProperties: false,
            MaxPayloadBytes: 4096),
        MaxInputChars: 1500,
        MaxContextChars: 4000,
        MaxOutputTokens: 300,
        Temperature: 0.0,
        QuotaPerWindow: 30,
        QuotaWindow: TimeSpan.FromMinutes(1));
}
