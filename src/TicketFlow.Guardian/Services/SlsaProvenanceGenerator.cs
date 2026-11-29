namespace TicketFlow.Guardian.Services;

using System.Text.Json;

public class SlsaProvenanceGenerator : ISlsaProvenanceGenerator
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public string GeneratePredicateJson(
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

        var predicateObj = CreatePredicateObject(repo, commitSha, refName, runId);
        return JsonSerializer.Serialize(predicateObj, JsonOptions);
    }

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

        var predicateObj = CreatePredicateObject(repo, commitSha, refName, runId);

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
            predicate = predicateObj
        };

        return JsonSerializer.Serialize(statement, JsonOptions);
    }

    private static object CreatePredicateObject(
        string repo,
        string commitSha,
        string refName,
        string runId)
    {
        var now = DateTime.UtcNow.ToString("o");

        return new
        {
            // SLSA v0.2 top-level builder field (required by Cosign's built-in slsaprovenance validator)
            builder = new
            {
                id = $"https://github.com/{repo}/.github/workflows/guardian.yml@{refName}"
            },
            buildType = "https://actions.github.com/buildtypes/v1",
            invocation = new
            {
                configSource = new
                {
                    uri = $"git+https://github.com/{repo}@{commitSha}",
                    digest = new Dictionary<string, string> { ["gitCommit"] = commitSha },
                    entryPoint = ".github/workflows/guardian.yml"
                },
                parameters = new Dictionary<string, string>
                {
                    ["ref"] = refName
                },
                environment = new Dictionary<string, string>
                {
                    ["github_run_id"] = runId
                }
            },
            materials = new[]
            {
                new
                {
                    uri = $"git+https://github.com/{repo}@{commitSha}",
                    digest = new Dictionary<string, string> { ["gitCommit"] = commitSha }
                }
            },

            // SLSA v1.0 specifications (buildDefinition & runDetails)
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
                        repository_id = Environment.GetEnvironmentVariable("GITHUB_REPOSITORY_ID") ?? repo,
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
        };
    }
}
