using System.Net;
using System.Text;
using Microsoft.Extensions.Configuration;
using TicketFlow.Infrastructure.Secrets;
using Xunit;

namespace TicketFlow.Integration.Tests;

public class KeyVaultSecretProviderTests
{
    [Fact]
    public async Task LoadAllSecretsAsync_MapsDoubleDashToColon_AndSkipsDisabledSecrets()
    {
        using var handler = new StubKeyVaultHandler();
        using var httpClient = new HttpClient(handler);

        var env = new Dictionary<string, string?>
        {
            ["IDENTITY_ENDPOINT"] = "http://127.0.0.1:41234/msi/token",
            ["IDENTITY_HEADER"] = "test-identity-header"
        };

        var client = new AzureKeyVaultClient(httpClient, key => env.GetValueOrDefault(key));
        var secrets = await client.LoadAllSecretsAsync(new Uri("https://kv-ticketflow-dev.vault.azure.net"));

        Assert.Equal(2, secrets.Count);
        Assert.Equal("Host=pg;Database=ticketflow", secrets["ConnectionStrings:Default"]);
        Assert.Equal("test-stripe-secret-placeholder", secrets["Stripe:SecretKey"]);
        Assert.False(secrets.ContainsKey("DisabledSecret"));
        Assert.Equal("test-identity-header", handler.LastIdentityHeader);
    }

    [Fact]
    public void AddAzureKeyVaultSecrets_SkipsWhenVaultUriIsEmpty()
    {
        var builder = new TestConfigurationBuilder();
        builder.AddAzureKeyVaultSecrets(null);
        builder.AddAzureKeyVaultSecrets("   ");

        Assert.Empty(builder.Sources);
    }

    [Fact]
    public void AddAzureKeyVaultSecrets_RejectsNonHttpsUri_FailClosed()
    {
        var builder = new TestConfigurationBuilder();
        Assert.Throws<ArgumentException>(() =>
            builder.AddAzureKeyVaultSecrets("http://kv-ticketflow-dev.vault.azure.net"));
    }

    [Fact]
    public void AzureKeyVaultConfigurationProvider_LoadsSecretsIntoProvider()
    {
        using var handler = new StubKeyVaultHandler();
        Environment.SetEnvironmentVariable("IDENTITY_ENDPOINT", "http://127.0.0.1:41234/msi/token");
        Environment.SetEnvironmentVariable("IDENTITY_HEADER", "test-header");

        try
        {
            var builder = new TestConfigurationBuilder();
            builder.AddAzureKeyVaultSecrets("https://kv-ticketflow-dev.vault.azure.net", handler);

            Assert.Single(builder.Sources);
            var provider = builder.Sources[0].Build(builder);
            provider.Load();

            Assert.True(provider.TryGet("ConnectionStrings:Default", out var dbConn));
            Assert.Equal("Host=pg;Database=ticketflow", dbConn);

            Assert.True(provider.TryGet("Stripe:SecretKey", out var stripeKey));
            Assert.Equal("test-stripe-secret-placeholder", stripeKey);
        }
        finally
        {
            Environment.SetEnvironmentVariable("IDENTITY_ENDPOINT", null);
            Environment.SetEnvironmentVariable("IDENTITY_HEADER", null);
        }
    }

    private sealed class TestConfigurationBuilder : IConfigurationBuilder
    {
        public IDictionary<string, object> Properties { get; } = new Dictionary<string, object>();
        public IList<IConfigurationSource> Sources { get; } = [];

        public IConfigurationBuilder Add(IConfigurationSource source)
        {
            Sources.Add(source);
            return this;
        }

        public IConfigurationRoot Build() => throw new NotSupportedException();
    }

    private sealed class StubKeyVaultHandler : HttpMessageHandler
    {
        public string? LastIdentityHeader { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            var url = request.RequestUri?.ToString() ?? string.Empty;

            if (url.Contains("/msi/token", StringComparison.Ordinal))
            {
                if (request.Headers.TryGetValues("X-IDENTITY-HEADER", out var values))
                {
                    LastIdentityHeader = values.FirstOrDefault();
                }

                return Task.FromResult(JsonResponse("{\"access_token\":\"mock-jwt-token\"}"));
            }

            if (url.Contains("/secrets?", StringComparison.Ordinal))
            {
                const string listPayload = """
                {
                  "value": [
                    {
                      "id": "https://kv-ticketflow-dev.vault.azure.net/secrets/ConnectionStrings--Default",
                      "attributes": { "enabled": true }
                    },
                    {
                      "id": "https://kv-ticketflow-dev.vault.azure.net/secrets/Stripe--SecretKey",
                      "attributes": { "enabled": true }
                    },
                    {
                      "id": "https://kv-ticketflow-dev.vault.azure.net/secrets/DisabledSecret",
                      "attributes": { "enabled": false }
                    }
                  ]
                }
                """;
                return Task.FromResult(JsonResponse(listPayload));
            }

            if (url.Contains("/secrets/ConnectionStrings--Default", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse("{\"value\":\"Host=pg;Database=ticketflow\"}"));
            }

            if (url.Contains("/secrets/Stripe--SecretKey", StringComparison.Ordinal))
            {
                return Task.FromResult(JsonResponse("{\"value\":\"test-stripe-secret-placeholder\"}"));
            }

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        private static HttpResponseMessage JsonResponse(string json) =>
            new(HttpStatusCode.OK)
            {
                Content = new StringContent(json, Encoding.UTF8, "application/json")
            };
    }
}
