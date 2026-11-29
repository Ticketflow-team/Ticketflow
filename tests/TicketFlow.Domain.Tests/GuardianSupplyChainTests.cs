namespace TicketFlow.Domain.Tests;

using System.Text.Json;
using TicketFlow.Guardian.Services;
using Xunit;

public class GuardianSupplyChainTests
{
    [Fact]
    public void SlsaProvenanceGenerator_ShouldGenerateValidInTotoStatementV1()
    {
        // Arrange
        var generator = new SlsaProvenanceGenerator();
        var subjectName = "ghcr.io/ticketflow-team/ticketflow/ticketflow-api:latest";
        var subjectDigest = "sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855";
        var repo = "Ticketflow-team/Ticketflow";
        var commitSha = "5b998d21f3cf0d65ebb2ffdd9f6faaa550907c35";
        var refName = "refs/heads/main";
        var runId = "123456789";

        // Act
        var jsonString = generator.GenerateProvenanceJson(
            subjectName,
            subjectDigest,
            repo: repo,
            commitSha: commitSha,
            refName: refName,
            runId: runId);

        // Assert
        Assert.NotNull(jsonString);
        using var doc = JsonDocument.Parse(jsonString);
        var root = doc.RootElement;

        // in-toto Statement v1
        Assert.Equal("https://in-toto.io/Statement/v1", root.GetProperty("_type").GetString());
        Assert.Equal("https://slsa.dev/provenance/v1", root.GetProperty("predicateType").GetString());

        // Subject
        var subjectArray = root.GetProperty("subject");
        Assert.Equal(1, subjectArray.GetArrayLength());
        var firstSubject = subjectArray[0];
        Assert.Equal(subjectName, firstSubject.GetProperty("name").GetString());
        Assert.Equal("e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            firstSubject.GetProperty("digest").GetProperty("sha256").GetString());

        // Predicate
        var predicate = root.GetProperty("predicate");
        var buildDef = predicate.GetProperty("buildDefinition");
        Assert.Equal("https://actions.github.com/buildtypes/v1", buildDef.GetProperty("buildType").GetString());
        Assert.Equal(".github/workflows/guardian.yml", buildDef.GetProperty("externalParameters").GetProperty("workflow").GetString());

        var runDetails = predicate.GetProperty("runDetails");
        Assert.Contains(repo, runDetails.GetProperty("builder").GetProperty("id").GetString());
        Assert.Contains(runId, runDetails.GetProperty("metadata").GetProperty("invocationId").GetString());
    }

    [Fact]
    public void SlsaProvenanceGenerator_ShouldGenerateValidPredicateWithTopLevelBuilderForCosign()
    {
        // Arrange
        var generator = new SlsaProvenanceGenerator();
        var repo = "Ticketflow-team/Ticketflow";
        var commitSha = "5b998d21f3cf0d65ebb2ffdd9f6faaa550907c35";
        var refName = "refs/heads/main";
        var runId = "987654321";

        // Act
        var predicateJson = generator.GeneratePredicateJson(
            "dummy-image",
            "sha256:e3b0c44298fc1c149afbf4c8996fb92427ae41e4649b934ca495991b7852b855",
            repo: repo,
            commitSha: commitSha,
            refName: refName,
            runId: runId);

        // Assert
        Assert.NotNull(predicateJson);
        using var doc = JsonDocument.Parse(predicateJson);
        var root = doc.RootElement;

        // Must have top-level builder for cosign built-in slsaprovenance validator
        Assert.True(root.TryGetProperty("builder", out var builder));
        Assert.Contains(repo, builder.GetProperty("id").GetString());

        // Must have SLSA v1.0 specifications
        Assert.True(root.TryGetProperty("buildDefinition", out var buildDef));
        Assert.Equal("https://actions.github.com/buildtypes/v1", buildDef.GetProperty("buildType").GetString());
    }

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
    public void KyvernoPolicy_ShouldEnforceKeylessSigstoreAndSlsa()
    {
        var repoRoot = FindRepoRoot();
        var policyPath = Path.Combine(repoRoot, "infra", "k8s", "kyverno-policy.yaml");
        Assert.True(File.Exists(policyPath), $"Kyverno policy must exist at {policyPath}");

        var content = File.ReadAllText(policyPath);
        Assert.Contains("kind: ClusterPolicy", content);
        Assert.Contains("verifyImages", content);
        Assert.Contains("issuer: https://token.actions.githubusercontent.com", content);
        Assert.Contains("predicateType: https://slsa.dev/provenance/v1", content);
        Assert.Contains("validationFailureAction: Enforce", content);
    }
}
