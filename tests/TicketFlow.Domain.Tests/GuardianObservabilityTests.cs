using System.Text.Json;
using Xunit;

namespace TicketFlow.Domain.Tests;

public class GuardianObservabilityTests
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
    public void ObservabilityStack_ComposeAndConfigs_ExistAndBindLocalhostOnly()
    {
        var repoRoot = FindRepoRoot();

        var composePath = Path.Combine(repoRoot, "docker-compose.observability.yml");
        Assert.True(File.Exists(composePath), "docker-compose.observability.yml must exist");
        var composeContent = File.ReadAllText(composePath);

        // T23: Ensure no public port exposure — all ports bound to 127.0.0.1
        Assert.Contains("127.0.0.1:4317:4317", composeContent);
        Assert.Contains("127.0.0.1:9090:9090", composeContent);
        Assert.Contains("127.0.0.1:3100:3100", composeContent);
        Assert.Contains("127.0.0.1:3000:3000", composeContent);
        Assert.Contains("otel-collector:", composeContent);
        Assert.Contains("prometheus:", composeContent);
        Assert.Contains("loki:", composeContent);
        Assert.Contains("grafana:", composeContent);
        Assert.Contains("falco:", composeContent);

        Assert.True(File.Exists(Path.Combine(repoRoot, "infra", "observability", "otel-collector-config.yaml")));
        Assert.True(File.Exists(Path.Combine(repoRoot, "infra", "observability", "prometheus.yml")));
        Assert.True(File.Exists(Path.Combine(repoRoot, "infra", "observability", "loki-config.yaml")));
        Assert.True(File.Exists(Path.Combine(repoRoot, "infra", "observability", "promtail-config.yaml")));
        Assert.True(File.Exists(Path.Combine(repoRoot, "infra", "observability", "grafana", "provisioning", "datasources", "datasources.yml")));
    }

    [Fact]
    public void GrafanaSecurityDashboard_ShouldBeValidJsonWithRequiredPanels()
    {
        var repoRoot = FindRepoRoot();
        var dashboardPath = Path.Combine(
            repoRoot,
            "infra",
            "observability",
            "grafana",
            "dashboards",
            "ticketflow-security-dashboard.json");

        Assert.True(File.Exists(dashboardPath), "Grafana security dashboard JSON must exist");
        var json = File.ReadAllText(dashboardPath);

        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;
        Assert.Equal("ticketflow-guardian-p24", root.GetProperty("uid").GetString());
        var panels = root.GetProperty("panels");
        Assert.True(panels.GetArrayLength() >= 4, "Dashboard must contain at least 4 panels");
    }

    [Fact]
    public void FalcoRules_ShouldDetectShellSpawnAndPrivilegeEscalation()
    {
        var repoRoot = FindRepoRoot();
        var falcoPath = Path.Combine(repoRoot, "infra", "observability", "falco-rules.yaml");

        Assert.True(File.Exists(falcoPath), "Falco runtime rules must exist");
        var content = File.ReadAllText(falcoPath);

        Assert.Contains("TicketFlow Shell Spawned in Container", content);
        Assert.Contains("TicketFlow Sensitive File Read Attempt", content);
        Assert.Contains("TicketFlow Runtime Package Manager Execution", content);
        Assert.Contains("TicketFlow Privilege Escalation Attempt", content);
        Assert.Contains("priority: CRITICAL", content);
    }
}
