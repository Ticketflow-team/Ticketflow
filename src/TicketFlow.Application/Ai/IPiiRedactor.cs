namespace TicketFlow.Application.Ai;

/// <summary>
/// Per-request ephemeral pseudonymization table so identical PII values map to the same
/// placeholder (e.g. &lt;EMAIL_1&gt;) across UserText and Context within a single call,
/// then are discarded immediately after the request finishes (DEV-23 / T27 / OWASP LLM02).
/// </summary>
public sealed class PiiRedactionContext
{
    private readonly Dictionary<string, string> _valueToPlaceholder = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _categoryCounters = new(StringComparer.Ordinal);

    public string GetOrCreatePlaceholder(string category, string rawValue, bool deterministicRedactedOnly = false)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(category);
        ArgumentNullException.ThrowIfNull(rawValue);

        if (deterministicRedactedOnly)
        {
            return $"<{category}_REDACTED>";
        }

        var compositeKey = $"{category}\u001f{rawValue}";
        if (_valueToPlaceholder.TryGetValue(compositeKey, out var existing))
        {
            return existing;
        }

        var nextIndex = _categoryCounters.TryGetValue(category, out var current) ? current + 1 : 1;
        _categoryCounters[category] = nextIndex;

        var placeholder = $"<{category}_{nextIndex}>";
        _valueToPlaceholder[compositeKey] = placeholder;
        return placeholder;
    }
}

/// <summary>
/// Result of PII and secret redaction. <see cref="Ok"/> = false signals a fail-closed abort
/// (e.g., required Presidio analyzer unavailable): callers MUST NOT send unredacted text.
/// </summary>
public sealed record PiiRedactionResult(
    bool Ok,
    string RedactedText,
    int RedactedCount,
    IReadOnlyList<string> DetectedCategories,
    string? FailureReason = null)
{
    public static PiiRedactionResult Failed(string reason) =>
        new(false, string.Empty, 0, Array.Empty<string>(), reason);
}

/// <summary>
/// Scrubs PII and credentials before any text crosses the external LLM trust boundary (T27 / LLM02).
/// </summary>
public interface IPiiRedactor
{
    Task<PiiRedactionResult> RedactAsync(string text, PiiRedactionContext context, CancellationToken ct = default);
}
