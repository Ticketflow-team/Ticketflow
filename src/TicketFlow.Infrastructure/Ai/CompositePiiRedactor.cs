namespace TicketFlow.Infrastructure.Ai;

using TicketFlow.Application.Ai;

/// <summary>
/// Two-stage defense-in-depth PII redactor (DEV-23 / T27 / OWASP LLM02):
/// Stage 1 runs NLP-based <see cref="PresidioPiiRedactor"/> (if configured);
/// Stage 2 always runs <see cref="DeterministicPiiRedactor"/> for credentials, PANs, IBANs, emails, phones, and IPs.
/// </summary>
public sealed class CompositePiiRedactor : IPiiRedactor
{
    private readonly List<IPiiRedactor> _stages;

    public CompositePiiRedactor(IEnumerable<IPiiRedactor> stages)
    {
        ArgumentNullException.ThrowIfNull(stages);
        _stages = stages.ToList();
        if (_stages.Count == 0)
        {
            throw new ArgumentException("At least one PII redaction stage must be registered.", nameof(stages));
        }
    }

    public async Task<PiiRedactionResult> RedactAsync(
        string text,
        PiiRedactionContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        var currentText = text ?? string.Empty;
        var totalRedacted = 0;
        var categories = new HashSet<string>(StringComparer.Ordinal);

        foreach (var stage in _stages)
        {
            var stageResult = await stage.RedactAsync(currentText, context, ct);
            if (!stageResult.Ok)
            {
                // Fail-closed: abort immediately if any stage signals a hard failure.
                return PiiRedactionResult.Failed(stageResult.FailureReason ?? "redaction_stage_failed");
            }

            // If an optional stage degraded gracefully with empty RedactedText and a non-null reason,
            // preserve currentText so the deterministic stage still scrubs the full input.
            if (!string.IsNullOrEmpty(stageResult.RedactedText) || string.IsNullOrEmpty(currentText))
            {
                currentText = stageResult.RedactedText;
            }

            totalRedacted += stageResult.RedactedCount;
            foreach (var category in stageResult.DetectedCategories)
            {
                categories.Add(category);
            }
        }

        return new PiiRedactionResult(
            Ok: true,
            RedactedText: currentText,
            RedactedCount: totalRedacted,
            DetectedCategories: categories.OrderBy(c => c, StringComparer.Ordinal).ToArray());
    }
}
