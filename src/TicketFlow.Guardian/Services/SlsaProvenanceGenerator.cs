namespace TicketFlow.Guardian.Services;

using System.Text.Json;

public class SlsaProvenanceGenerator : ISlsaProvenanceGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string GenerateProvenanceJson(
        string subjectName,
        string subjectDigest,
        string? repo = null,
        string? commitSha = null,
        string? refName = null,
        string? runId = null)
    {
        repo ??= Environment.GetEnvironmentVariable("GITHUB_REPOSITORY") ?? "Ticketflow-team/Ticketflow";
        commitSha ??= Environment.GetEnvironmentVariable("GITHUB_SHA") ?? "0000000000000000000000000000000000000000";
        refName ??= Environment.GetEnvironmentVariable("GITHUB_REF") ?? "refs/heads/main";
        runId ??= Environment.GetEnvironmentVariable("GITHUB_RUN_ID") ?? "local";

        var cleanDigest = subjectDigest.StartsWith("sha256:", StringComparison.OrdinalIgnoreCase)
            ? subjectDigest[7..]
            : subjectDigest;

        var now = DateTime.UtcNow.ToString("o");

        var statement = new
        {
            _type = "https://in-toto.io/Statement/v1",
            subject = new[]
            {
                new
                {
                    name = subjectName,
                    digest = new Dictionary<string, string>
                    {
                        ["sha256"] = cleanDigest
                    }
                }
            },
            predicateType = "https://slsa.dev/provenance/v1",
            predicate = new
            {
                buildDefinition = new
                {
                    buildType = "https://actions.github.com/buildtypes/v1",
                    externalParameters = new
                    {
                        workflow = ".github/workflows/guardian.yml",
                        repository = $"https://github.com/{repo}",
                        @ref = refName
                    },
                    internalParameters = new
                    {
                        github = new
                        {
                            event_name = Environment.GetEnvironmentVariable("GITHUB_EVENT_NAME") ?? "push",
                            repository_id = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY_ID") ?? "Ticketflow-team/Ticketflow",
                            run_id = runId,
                            run_attempt = Environment.GetEnvironmentVariable("GITHUB_RUN_ATTEMPT") ?? "1"
                        }
                    },
                    resolvedDependencies = new[]
                    {
                        new
                        {
                            uri = $"git+https://github.com/{repo}@{commitSha}",
                            digest = new Dictionary<string, string>
                            {
                                ["gitCommit"] = commitSha
                            }
                        }
                    }
                },
                runDetails = new
                {
                    builder = new
                    {
                        id = $"https://github.com/{repo}/.github/workflows/guardian.yml@{refName}"
                    },
                    metadata = new
                    {
                        invocationId = $"https://github.com/{repo}/actions/runs/{runId}",
                        startedOn = now
                    }
                }
            }
        };

        return JsonSerializer.Serialize(statement, JsonOptions);
    }
}
