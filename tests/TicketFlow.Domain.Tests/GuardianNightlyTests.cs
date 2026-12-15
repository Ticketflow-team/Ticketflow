using Xunit;

namespace TicketFlow.Domain.Tests;

public class GuardianNightlyTests
{
    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                File.Exists(Path.Combine(current.FullName, "TicketFlow.sln")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }

    [Fact]
    public void NightlyWorkflow_ShouldExistAndContainAllFourSecurityJobs()
    {
        var repoRoot = FindRepoRoot();
        var nightlyPath = Path.Combine(repoRoot, ".github", "workflows", "nightly.yml");

        Assert.True(File.Exists(nightlyPath), ".github/workflows/nightly.yml must exist");
        var content = File.ReadAllText(nightlyPath);

        // Schedule & least-privilege hardening
        Assert.Contains("schedule:", content);
        Assert.Contains("cron:", content);
        Assert.Contains("workflow_dispatch:", content);
        Assert.Contains("persist-credentials: false", content);

        // 4 required P26 jobs
        Assert.Contains("nightly-zap-full:", content);
        Assert.Contains("nightly-garak-llm:", content);
        Assert.Contains("nightly-stryker-mutation:", content);
        Assert.Contains("nightly-prod-image-rescan:", content);

        // Core tools
        Assert.Contains("zap-full-scan.py", content);
        Assert.Contains("garak", content);
        Assert.Contains("dotnet stryker", content);
        Assert.Contains("trivy image", content);
    }
}
