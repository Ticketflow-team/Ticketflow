namespace TicketFlow.Infrastructure.Ai;

/// <summary>
/// Configuration for the TicketFlow external LLM Gateway (DEV-23 / T26-T30).
/// Secrets (API credentials) come exclusively from Azure Key Vault or environment variables
/// (e.g. LLM_API_KEY) — never committed in source control or appsettings.json.
/// </summary>
public sealed class LlmGatewayOptions
{
    public const string SectionName = "Llm";

    /// <summary>Default Google Gemini REST API base address.</summary>
    public static readonly Uri DefaultGeminiBaseUri = new("https://generativelanguage.googleapis.com");

    public string Provider { get; set; } = "Gemini";

    /// <summary>
    /// Exact pinned model identifier (e.g. "gemini-2.5-flash"). Must never be empty or end with "latest" (T30 / LLM03).
    /// </summary>
    public string Model { get; set; } = string.Empty;

    /// <summary>
    /// External provider credential loaded from Key Vault / env (LLM_API_KEY). Sent via HTTP header, never in URL query.
    /// </summary>
    public string? ProviderCredential { get; set; }

    public Uri BaseUri { get; set; } = DefaultGeminiBaseUri;

    /// <summary>Optional Microsoft Presidio analyzer HTTP endpoint (e.g. http://127.0.0.1:5001).</summary>
    public Uri? PresidioAnalyzerUri { get; set; }

    /// <summary>
    /// When true (recommended for staging/prod), any Presidio outage or misconfiguration
    /// aborts the LLM request fail-closed instead of sending text without NLP redaction (T27).
    /// </summary>
    public bool RequirePresidio { get; set; }

    public double PresidioScoreThreshold { get; set; } = 0.5;

    public int PresidioTimeoutMs { get; set; } = 3000;

    public int RequestTimeoutMs { get; set; } = 10000;

    public int MaxRetries { get; set; } = 2;

    public int RetryBaseDelayMs { get; set; } = 250;

    public int CircuitBreakerFailureThreshold { get; set; } = 5;

    public int CircuitBreakerOpenSeconds { get; set; } = 30;

    public bool EnableQuotaEnforcement { get; set; } = true;

    public int GlobalQuotaPerMinute { get; set; } = 120;
}
