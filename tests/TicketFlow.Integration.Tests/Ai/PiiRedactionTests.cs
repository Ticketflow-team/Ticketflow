namespace TicketFlow.Integration.Tests.Ai;

using System.Net;
using System.Text;
using TicketFlow.Application.Ai;
using TicketFlow.Infrastructure.Ai;

/// <summary>
/// DEV-23 / T27 (OWASP LLM02) — PII &amp; secret redaction tests covering Stage 1 (Presidio)
/// and Stage 2 (deterministic Luhn/Mod-97/regex scrubber) + fail-closed guarantees.
/// </summary>
public sealed class PiiRedactionTests
{
    [Fact]
    public async Task T27_DeterministicRedactor_PseudonymizesEmailsConsistently_AndRedactsCardsAndSecrets()
    {
        var redactor = new DeterministicPiiRedactor();
        var ctx = new PiiRedactionContext();

        // Build synthetic test credentials dynamically so static secret scanners do not false-positive.
        var syntheticGoogleCred = string.Concat("AIza", "SySyntheticTestValue", "000000000000000");
        var syntheticStripeCred = string.Concat("sk_", "test_", "SyntheticDemoValue123456");
        var syntheticJwt = string.Concat("eyJhbGciOiJSUzI1NiJ9", ".", "eyJzdWIiOiJ1c2VyLTEyMyJ9", ".", "c2lnbmF0dXJlMTIzNDU2Nzg5");

        var userText = $"Contact alice@example.com or bob@example.org. Repeat: alice@example.com. " +
                       $"Card 4532-0151-1283-0366. Keys: {syntheticGoogleCred}, {syntheticStripeCred}, {syntheticJwt}.";

        var result = await redactor.RedactAsync(userText, ctx);

        Assert.True(result.Ok);
        Assert.DoesNotContain("alice@example.com", result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain("bob@example.org", result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain("4532-0151-1283-0366", result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain(syntheticGoogleCred, result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain(syntheticStripeCred, result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain(syntheticJwt, result.RedactedText, StringComparison.Ordinal);

        // Same email pseudonymized consistently within the same request; card/secrets non-correlatable.
        Assert.Contains("Contact <EMAIL_1> or <EMAIL_2>. Repeat: <EMAIL_1>.", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("<CREDIT_CARD_REDACTED>", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("<SECRET_REDACTED>", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("EMAIL", result.DetectedCategories);
        Assert.Contains("CREDIT_CARD", result.DetectedCategories);
        Assert.Contains("SECRET", result.DetectedCategories);
    }

    [Fact]
    public async Task T27_DeterministicRedactor_DoesNotFalsePositive_OnNonLuhnNumbersOrIsoDates()
    {
        var redactor = new DeterministicPiiRedactor();
        var ctx = new PiiRedactionContext();

        // 4532-0151-1283-0367 fails Luhn (last digit altered by +1); date is ISO format.
        const string safeText = "Event on 2026-12-21 with reference 4532015112830367 and price 4500 cents.";
        var result = await redactor.RedactAsync(safeText, ctx);

        Assert.True(result.Ok);
        Assert.Equal(safeText, result.RedactedText);
        Assert.Equal(0, result.RedactedCount);
    }

    [Fact]
    public async Task T27_DeterministicRedactor_RedactsValidIbanPhoneAndIpAddress()
    {
        var redactor = new DeterministicPiiRedactor();
        var ctx = new PiiRedactionContext();

        const string input = "Buyer phone +33 6 12 34 56 78, local 06.12.34.56.78, IP 192.168.10.42, IBAN FR76 3000 6000 0112 3456 7890 189.";
        var result = await redactor.RedactAsync(input, ctx);

        Assert.True(result.Ok);
        Assert.DoesNotContain("34 56 78", result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain("192.168.10.42", result.RedactedText, StringComparison.Ordinal);
        Assert.DoesNotContain("FR76", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("<PHONE_1>", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("<IP_1>", result.RedactedText, StringComparison.Ordinal);
        Assert.Contains("<IBAN_REDACTED>", result.RedactedText, StringComparison.Ordinal);
    }

    [Fact]
    public async Task T27_PresidioRedactor_AppliesSpansInOrder_AndResolvesOverlaps()
    {
        const string input = "Alice Dupont booked tickets from Paris for Alice Dupont.";
        var presidioJson = """
            [
              { "entity_type": "PERSON", "start": 0, "end": 12, "score": 0.92 },
              { "entity_type": "PERSON", "start": 0, "end": 5, "score": 0.70 },
              { "entity_type": "LOCATION", "start": 33, "end": 38, "score": 0.88 },
              { "entity_type": "PERSON", "start": 43, "end": 55, "score": 0.91 }
            ]
            """;

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(presidioJson, Encoding.UTF8, "application/json")
        });
        using var httpClient = new HttpClient(handler);

        var options = new LlmGatewayOptions
        {
            PresidioAnalyzerUri = new Uri("http://127.0.0.1:5001"),
            RequirePresidio = true
        };

        var redactor = new PresidioPiiRedactor(httpClient, options);
        var result = await redactor.RedactAsync(input, new PiiRedactionContext());

        Assert.True(result.Ok);
        Assert.Equal("<PERSON_1> booked tickets from <LOCATION_1> for <PERSON_1>.", result.RedactedText);
        Assert.Equal(3, result.RedactedCount);
    }

    [Fact]
    public async Task T27_PresidioRedactor_FailsClosed_WhenRequiredAndUnavailable()
    {
        using var handler = new StubHttpMessageHandler(_ => throw new HttpRequestException("Connection refused"));
        using var httpClient = new HttpClient(handler);

        var options = new LlmGatewayOptions
        {
            PresidioAnalyzerUri = new Uri("http://127.0.0.1:5001"),
            RequirePresidio = true
        };

        var redactor = new PresidioPiiRedactor(httpClient, options);
        var result = await redactor.RedactAsync("Alice Dupont alice@example.com", new PiiRedactionContext());

        Assert.False(result.Ok);
        Assert.Equal(string.Empty, result.RedactedText);
        Assert.Equal("presidio_unreachable", result.FailureReason);
    }

    [Fact]
    public async Task T27_CompositeRedactor_RunsPresidioThenDeterministic_AndLinksContextAcrossCalls()
    {
        var presidioJson = """
            [
              { "entity_type": "PERSON", "start": 6, "end": 18, "score": 0.95 }
            ]
            """;

        using var handler = new StubHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(presidioJson, Encoding.UTF8, "application/json")
        });
        using var httpClient = new HttpClient(handler);

        var options = new LlmGatewayOptions
        {
            PresidioAnalyzerUri = new Uri("http://127.0.0.1:5001"),
            RequirePresidio = true
        };

        var composite = new CompositePiiRedactor(new IPiiRedactor[]
        {
            new PresidioPiiRedactor(httpClient, options),
            new DeterministicPiiRedactor()
        });

        var sharedContext = new PiiRedactionContext();
        var userResult = await composite.RedactAsync("Hello Alice Dupont, email alice@example.com!", sharedContext);
        var contextJson = """{"buyerEmail":"alice@example.com","card":"4532-0151-1283-0366"}""";
        var contextResult = await new DeterministicPiiRedactor().RedactAsync(contextJson, sharedContext);

        Assert.True(userResult.Ok);
        Assert.Equal("Hello <PERSON_1>, email <EMAIL_1>!", userResult.RedactedText);

        Assert.True(contextResult.Ok);
        // Same <EMAIL_1> placeholder links UserText and Context without ever leaking the real address.
        Assert.Equal("""{"buyerEmail":"<EMAIL_1>","card":"<CREDIT_CARD_REDACTED>"}""", contextResult.RedactedText);
    }

    private sealed class StubHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            => Task.FromResult(responder(request));
    }
}
