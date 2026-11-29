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
    public void HealthEndpoints_AreWellFormedUriPaths(string endpoint)
    {
        Assert.StartsWith("/", endpoint);
        Assert.Contains("health", endpoint);
    }
}
