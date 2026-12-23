namespace TicketFlow.Application.Ai;

/// <summary>
/// Réponse structurée de l'assistant client (chatbot) renvoyée par le LLM.
/// Lecture seule : aucun champ ne déclenche d'action (remboursement, paiement, annulation).
/// </summary>
public sealed record AssistantReply(
    string Answer,
    IReadOnlyList<string> Suggestions);

/// <summary>
/// Politique serveur du purpose <see cref="LlmPurposes.AssistantAnswer"/> (chatbot d'assistance client).
/// Enregistrée dans l'allowlist DEV-23 (<see cref="ILlmPurposeRegistry"/>). L'assistant informe
/// uniquement à partir du contexte fourni (FAQ, événements publiés, commandes de l'utilisateur) et
/// ne peut exécuter aucune action — <em>l'IA propose, le serveur décide</em>.
/// </summary>
public static class AssistantAnswerPolicy
{
    public static LlmPurposePolicy Create() => new(
        Purpose: LlmPurposes.AssistantAnswer,
        SystemPrompt:
            "You are TicketFlow's customer support assistant. TicketFlow is an event ticketing platform " +
            "in Morocco; prices are in MAD. Answer ONLY using the provided CONTEXT (FAQ, published events, " +
            "and — when present — the signed-in user's OWN orders). " +
            "You can explain tickets, rotating QR passes, Stripe payment, security/passkeys, published events, " +
            "and the user's own orders. " +
            "You CANNOT perform any action: you never issue refunds, cancel or pay orders, change accounts, " +
            "or reveal another user's data. If asked to do so, briefly explain how the user can do it themselves " +
            "or contact support. If the answer is not in the CONTEXT, say you don't have that information. " +
            "Reply in the user's language (default French), concise and friendly. " +
            "Return ONLY a JSON object with exact keys: answer (string), and suggestions " +
            "(array of 0 to 3 short follow-up questions the user might ask next).",
        ResponseSchema: new LlmJsonSchema(
            Properties: new Dictionary<string, LlmJsonPropertySchema>(StringComparer.Ordinal)
            {
                ["answer"] = new(
                    LlmJsonValueKind.JsonString,
                    Required: true,
                    MinLength: 1,
                    MaxLength: 1200),
                ["suggestions"] = new(
                    LlmJsonValueKind.JsonArray,
                    Required: true,
                    ItemSchema: new LlmJsonPropertySchema(
                        LlmJsonValueKind.JsonString,
                        Required: true,
                        MinLength: 2,
                        MaxLength: 80),
                    MaxItems: 3)
            },
            AllowAdditionalProperties: false,
            MaxPayloadBytes: 8192),
        MaxInputChars: 800,
        MaxContextChars: 8000,
        MaxOutputTokens: 500,
        Temperature: 0.3,
        QuotaPerWindow: 15,
        QuotaWindow: TimeSpan.FromMinutes(1));
}
