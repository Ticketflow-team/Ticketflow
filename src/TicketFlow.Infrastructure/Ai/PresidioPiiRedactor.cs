namespace TicketFlow.Infrastructure.Ai;

using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using TicketFlow.Application.Ai;

/// <summary>
/// Stage 1 NLP-based PII redactor backed by Microsoft Presidio Analyzer HTTP API (DEV-23 / T27 / OWASP LLM02).
/// Detects human names, addresses, and contextual entities that regexes cannot catch.
/// Enforces fail-closed behavior when <see cref="LlmGatewayOptions.RequirePresidio"/> is enabled.
/// </summary>
public sealed partial class PresidioPiiRedactor : IPiiRedactor
{
    private static readonly HashSet<string> NonCorrelatableCategories = new(StringComparer.OrdinalIgnoreCase)
    {
        "CREDIT_CARD",
        "IBAN_CODE",
        "CRYPTO",
        "US_SSN",
        "US_BANK_NUMBER",
        "API_KEY",
        "SECRET"
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _httpClient;
    private readonly LlmGatewayOptions _options;
    private readonly ILogger<PresidioPiiRedactor>? _logger;

    public PresidioPiiRedactor(
        HttpClient httpClient,
        LlmGatewayOptions options,
        ILogger<PresidioPiiRedactor>? logger = null)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        _httpClient = httpClient;
        _options = options;
        _logger = logger;
    }

    public async Task<PiiRedactionResult> RedactAsync(
        string text,
        PiiRedactionContext context,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(context);
        ct.ThrowIfCancellationRequested();

        if (string.IsNullOrEmpty(text))
        {
            return new PiiRedactionResult(true, text ?? string.Empty, 0, Array.Empty<string>());
        }

        if (_options.PresidioAnalyzerUri is null)
        {
            return _options.RequirePresidio
                ? PiiRedactionResult.Failed("presidio_not_configured")
                : new PiiRedactionResult(true, text, 0, Array.Empty<string>());
        }

        var analyzeUri = new Uri(_options.PresidioAnalyzerUri, "/analyze");
        var payload = new PresidioAnalyzeRequest(text, "en", _options.PresidioScoreThreshold);

        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeoutCts.CancelAfter(TimeSpan.FromMilliseconds(Math.Max(200, _options.PresidioTimeoutMs)));

        try
        {
            using var response = await _httpClient.PostAsJsonAsync(analyzeUri, payload, timeoutCts.Token);
            if (!response.IsSuccessStatusCode)
            {
                return HandleFailure("presidio_http_error", (int)response.StatusCode);
            }

            var findings = await response.Content.ReadFromJsonAsync<List<PresidioAnalyzeFinding>>(JsonOptions, timeoutCts.Token);
            if (findings is null)
            {
                return HandleFailure("presidio_invalid_payload", null);
            }

            return ApplyFindings(text, findings, context);
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            throw;
        }
        catch (OperationCanceledException)
        {
            return HandleFailure("presidio_timeout", null);
        }
        catch (HttpRequestException)
        {
            return HandleFailure("presidio_unreachable", null);
        }
        catch (JsonException)
        {
            return HandleFailure("presidio_invalid_json", null);
        }
    }

    private PiiRedactionResult HandleFailure(string reason, int? statusCode)
    {
        if (_logger is not null)
        {
            LogPresidioFailure(_logger, reason, statusCode, _options.RequirePresidio);
        }

        return _options.RequirePresidio
            ? PiiRedactionResult.Failed(reason)
            : new PiiRedactionResult(true, string.Empty, 0, Array.Empty<string>(), reason);
    }

    private static PiiRedactionResult ApplyFindings(
        string text,
        List<PresidioAnalyzeFinding> findings,
        PiiRedactionContext context)
    {
        if (findings.Count == 0)
        {
            return new PiiRedactionResult(true, text, 0, Array.Empty<string>());
        }

        // Filter to valid character spans inside text bounds and resolve overlaps deterministically:
        // prefer higher confidence score, then longer span.
        var validSpans = findings
            .Where(f => !string.IsNullOrWhiteSpace(f.EntityType) && f.Start >= 0 && f.End > f.Start && f.End <= text.Length)
            .OrderByDescending(f => f.Score)
            .ThenByDescending(f => f.End - f.Start)
            .ToList();

        var selected = new List<PresidioAnalyzeFinding>();
        foreach (var candidate in validSpans)
        {
            var overlaps = selected.Any(existing => candidate.Start < existing.End && candidate.End > existing.Start);
            if (!overlaps)
            {
                selected.Add(candidate);
            }
        }

        if (selected.Count == 0)
        {
            return new PiiRedactionResult(true, text, 0, Array.Empty<string>());
        }

        // Assign placeholders left-to-right so <PERSON_1> appears before <PERSON_2>,
        // then apply replacements in a single forward StringBuilder pass.
        selected.Sort((a, b) => a.Start.CompareTo(b.Start));

        var builder = new StringBuilder(text.Length);
        var categories = new HashSet<string>(StringComparer.Ordinal);
        var cursor = 0;

        foreach (var span in selected)
        {
            if (span.Start > cursor)
            {
                builder.Append(text, cursor, span.Start - cursor);
            }

            var category = NormalizeCategory(span.EntityType);
            var rawSlice = text[span.Start..span.End];
            var deterministicOnly = NonCorrelatableCategories.Contains(category);
            var placeholder = context.GetOrCreatePlaceholder(category, rawSlice, deterministicOnly);

            builder.Append(placeholder);
            categories.Add(category);
            cursor = span.End;
        }

        if (cursor < text.Length)
        {
            builder.Append(text, cursor, text.Length - cursor);
        }

        return new PiiRedactionResult(
            Ok: true,
            RedactedText: builder.ToString(),
            RedactedCount: selected.Count,
            DetectedCategories: categories.OrderBy(c => c, StringComparer.Ordinal).ToArray());
    }

    private static string NormalizeCategory(string entityType)
    {
        var upper = entityType.Trim().ToUpperInvariant();
        return upper switch
        {
            "EMAIL_ADDRESS" => "EMAIL",
            "PHONE_NUMBER" => "PHONE",
            "IP_ADDRESS" => "IP",
            "IBAN_CODE" => "IBAN",
            _ => upper
        };
    }

    [LoggerMessage(
        Level = LogLevel.Warning,
        Message = "Presidio PII analysis failed (reason={Reason}, status={StatusCode}, failClosed={FailClosed})")]
    private static partial void LogPresidioFailure(ILogger logger, string reason, int? statusCode, bool failClosed);

    private sealed record PresidioAnalyzeRequest(
        [property: JsonPropertyName("text")] string Text,
        [property: JsonPropertyName("language")] string Language,
        [property: JsonPropertyName("score_threshold")] double ScoreThreshold);

    private sealed record PresidioAnalyzeFinding(
        [property: JsonPropertyName("entity_type")] string EntityType,
        [property: JsonPropertyName("start")] int Start,
        [property: JsonPropertyName("end")] int End,
        [property: JsonPropertyName("score")] double Score);
}
