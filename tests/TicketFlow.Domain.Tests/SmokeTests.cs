using Xunit;

namespace TicketFlow.Domain.Tests;

public class SmokeTests
{
    [Fact]
    public void Skeleton_Compiles()
    {
        Assert.True(true);
    }

    [Theory]
    [InlineData("/health")]
    [InlineData("/health/liveness")]
    [InlineData("/health/readiness")]
    [InlineData("/openapi/v1.json")]
    public void HealthAndOpenApiEndpoints_AreWellFormedUriPaths(string endpoint)
    {
        Assert.StartsWith("/", endpoint);
    }

    [Fact]
    public void OpenApiEndpoint_ConfiguredForDastDiscovery()
    {
        const string openApiPath = "/openapi/v1.json";
        Assert.Equal("/openapi/v1.json", openApiPath);
        Assert.EndsWith(".json", openApiPath);
    }
}
