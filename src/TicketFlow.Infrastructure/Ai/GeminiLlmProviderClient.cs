namespace TicketFlow.Infrastructure.Ai;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using TicketFlow.Application.Ai;

/// <summary>
/// Layer 3 outbound HTTPS client for the Google Gemini REST API (DEV-23 / T26 / T27 / T29 / T30).
/// Enforces pinned model identifiers (rejects "latest"), separates systemInstruction from user content,
/// sends API credentials via HTTP header (never query string), and classifies transient vs permanent errors.
/// </summary>
public sealed class GeminiLlmProviderClient : ILlmProviderClient
{
    private const string ApiKeyHeaderName = "x-goog-api-key";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
    };

    private readonly HttpClient _httpClient;
    private readonly LlmGatewayOptions _options;

    public GeminiLlmProviderClient(HttpClient httpClient, LlmGatewayOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpClient);
        ArgumentNullException.ThrowIfNull(options);

        _httpClient = httpClient;
        _options = options;
    }

    public async Task<LlmProviderResponse> CompleteAsync(LlmProviderPrompt prompt, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(prompt);
        ct.ThrowIfCancellationRequested();

        if (!IsPinnedModelName(prompt.Model))
        {
            return new LlmProviderResponse(false, null, null, IsTransientFailure: false, LlmGatewayErrorCodes.ModelNotPinned);
        }

        if (string.IsNullOrWhiteSpace(_options.ProviderCredential))
        {
            return new LlmProviderResponse(false, null, null, IsTransientFailure: false, LlmGatewayErrorCodes.ProviderUnavailable);
        }

        var endpointUri = new Uri(
            _options.BaseUri,
            $"/v1beta/models/{Uri.EscapeDataString(prompt.Model)}:generateContent");

        var requestBody = new GeminiGenerateContentRequest(
            SystemInstruction: new GeminiContent(
                Role: null,
                Parts: [new GeminiPart(prompt.SystemInstruction)]),
            Contents:
            [
                new GeminiContent(
                    Role: "user",
                    Parts: [new GeminiPart(prompt.UserContent)])
            ],
            GenerationConfig: new GeminiGenerationConfig(
                Temperature: prompt.Temperature,
                MaxOutputTokens: prompt.MaxOutputTokens,
                ResponseMimeType: "application/json"));

        using var httpRequest = new HttpRequestMessage(HttpMethod.Post, endpointUri)
        {
            Content = JsonContent.Create(requestBody, options: JsonOptions)
        };

        // Pass credential in header instead of ?key= query string so URLs in logs/OTel never leak it (T27).
        httpRequest.Headers.TryAddWithoutValidation(ApiKeyHeaderName, _options.ProviderCredential);

        using var response = await _httpClient.SendAsync(httpRequest, ct);
        var statusCode = (int)response.StatusCode;

        if (!response.IsSuccessStatusCode)
        {
            var isTransient = response.StatusCode is HttpStatusCode.TooManyRequests
                or HttpStatusCode.InternalServerError
                or HttpStatusCode.BadGateway
                or HttpStatusCode.ServiceUnavailable
                or HttpStatusCode.GatewayTimeout;

            return new LlmProviderResponse(
                Ok: false,
                Content: null,
                StatusCode: statusCode,
                IsTransientFailure: isTransient,
                FailureReason: LlmGatewayErrorCodes.ProviderUnavailable);
        }

        var rawBody = await response.Content.ReadAsStringAsync(ct);
        if (string.IsNullOrWhiteSpace(rawBody))
        {
            return new LlmProviderResponse(false, null, statusCode, IsTransientFailure: false, LlmGatewayErrorCodes.OutputSchemaInvalid);
        }

        var extractedText = ExtractCandidateText(rawBody);
        if (string.IsNullOrWhiteSpace(extractedText))
        {
            return new LlmProviderResponse(false, null, statusCode, IsTransientFailure: false, LlmGatewayErrorCodes.OutputSchemaInvalid);
        }

        return new LlmProviderResponse(
            Ok: true,
            Content: extractedText,
            StatusCode: statusCode,
            IsTransientFailure: false);
    }

    /// <summary>
    /// Enforces T30 / OWASP LLM03 model pinning: rejects empty, path-unsafe, or mutable "latest" aliases.
    /// </summary>
    public static bool IsPinnedModelName(string? model)
    {
        if (string.IsNullOrWhiteSpace(model))
        {
            return false;
        }

        var trimmed = model.Trim();
        if (trimmed.Equals("latest", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith("-latest", StringComparison.OrdinalIgnoreCase) ||
            trimmed.EndsWith(":latest", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        foreach (var ch in trimmed)
        {
            if (!char.IsAsciiLetterOrDigit(ch) && ch is not ('-' or '.' or '_'))
            {
                return false;
            }
        }

        return true;
    }

    private static string? ExtractCandidateText(string rawBody)
    {
        try
        {
            using var doc = JsonDocument.Parse(rawBody);
            if (!doc.RootElement.TryGetProperty("candidates", out var candidates) ||
                candidates.ValueKind != JsonValueKind.Array ||
                candidates.GetArrayLength() == 0)
            {
                return null;
            }

            var firstCandidate = candidates[0];
            if (!firstCandidate.TryGetProperty("content", out var content) ||
                !content.TryGetProperty("parts", out var parts) ||
                parts.ValueKind != JsonValueKind.Array ||
                parts.GetArrayLength() == 0)
            {
                return null;
            }

            if (parts[0].TryGetProperty("text", out var textElement) &&
                textElement.ValueKind == JsonValueKind.String)
            {
                return textElement.GetString();
            }

            return null;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record GeminiGenerateContentRequest(
        GeminiContent SystemInstruction,
        IReadOnlyList<GeminiContent> Contents,
        GeminiGenerationConfig GenerationConfig);

    private sealed record GeminiContent(
        string? Role,
        IReadOnlyList<GeminiPart> Parts);

    private sealed record GeminiPart(string Text);

    private sealed record GeminiGenerationConfig(
        double Temperature,
        int MaxOutputTokens,
        string ResponseMimeType);
}
