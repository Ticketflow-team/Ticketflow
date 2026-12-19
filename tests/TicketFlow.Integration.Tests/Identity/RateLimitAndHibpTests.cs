namespace TicketFlow.Integration.Tests.Identity;

using System.Net;
using System.Text;
using System.Text.Json;
using TicketFlow.Infrastructure.Identity;

public class RateLimitAndHibpTests
{
    private sealed class RecordingHttpMessageHandler(Func<HttpRequestMessage, HttpResponseMessage> responder)
        : HttpMessageHandler
    {
        public List<HttpRequestMessage> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            Requests.Add(request);
            return Task.FromResult(responder(request));
        }
    }

    [Fact]
    public async Task T01_HibpChecker_SendsOnlyFiveCharSha1Prefix_AndDetectsCompromisedPassword()
    {
        const string samplePassword = "Password123!";
        var fullHash = HibpPwnedPasswordChecker.ComputeUpperSha1Hex(samplePassword);
        var prefix = fullHash[..5];
        var suffix = fullHash[5..];

        using var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent(
                $"00000000000000000000000000000000000:0\r\n{suffix}:42\r\n",
                Encoding.UTF8,
                "text/plain")
        });
        using var httpClient = new HttpClient(handler);
        var checker = new HibpPwnedPasswordChecker(httpClient);

        var result = await checker.CheckPasswordAsync(samplePassword);

        Assert.True(result.CheckPerformed);
        Assert.True(result.IsCompromised);
        Assert.Equal(42, result.BreachCount);

        var sentUri = handler.Requests.Single().RequestUri?.ToString() ?? string.Empty;
        Assert.EndsWith($"/range/{prefix}", sentUri, StringComparison.Ordinal);
        Assert.DoesNotContain(samplePassword, sentUri, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(fullHash, sentUri, StringComparison.OrdinalIgnoreCase);
        Assert.True(handler.Requests.Single().Headers.Contains("Add-Padding"));
    }

    [Fact]
    public async Task T01_HibpChecker_UncompromisedPassword_ReturnsFalse()
    {
        using var handler = new RecordingHttpMessageHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("AAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAAA:5\r\n", Encoding.UTF8, "text/plain")
        });
        using var httpClient = new HttpClient(handler);
        var checker = new HibpPwnedPasswordChecker(httpClient);

        var result = await checker.CheckPasswordAsync("Unique!Long#Passphrase_2026");

        Assert.True(result.CheckPerformed);
        Assert.False(result.IsCompromised);
        Assert.Equal(0, result.BreachCount);
    }

    [Fact]
    public async Task T01_HibpChecker_RemoteOutage_ReportsCheckNotPerformed()
    {
        using var handler = new RecordingHttpMessageHandler(_ =>
            new HttpResponseMessage(HttpStatusCode.ServiceUnavailable));
        using var httpClient = new HttpClient(handler);
        var checker = new HibpPwnedPasswordChecker(httpClient);

        var result = await checker.CheckPasswordAsync("AnyPassword#2026");

        Assert.False(result.CheckPerformed);
        Assert.False(result.IsCompromised);
    }

    [Fact]
    public void T06_SanitizedKeycloakRealm_EnablesBruteForceLockout()
    {
        var repoRoot = FindRepoRoot();
        var realmPath = Path.Combine(repoRoot, "keycloak", "ticketflow-realm.sanitized.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(realmPath));
        var root = doc.RootElement;

        Assert.True(root.GetProperty("bruteForceProtected").GetBoolean());
        Assert.Equal(5, root.GetProperty("failureFactor").GetInt32());
        Assert.Equal(60, root.GetProperty("waitIncrementSeconds").GetInt32());
        Assert.Equal(900, root.GetProperty("maxFailureWaitSeconds").GetInt32());
    }

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
