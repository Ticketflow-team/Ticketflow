namespace TicketFlow.Guardian.Commands;

using TicketFlow.Guardian.Services;

public class SlsaCommand
{
    private readonly ISlsaProvenanceGenerator _generator;

    public SlsaCommand(ISlsaProvenanceGenerator? generator = null)
    {
        _generator = generator ?? new SlsaProvenanceGenerator();
    }

    public async Task<int> ExecuteAsync(string[] args)
    {
        string? subjectName = null;
        string? subjectDigest = null;
        var outputPath = "slsa-provenance.intoto.jsonl";
        string? predicateOutputPath = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--subject-name", StringComparison.OrdinalIgnoreCase) || arg.Equals("-s", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    subjectName = args[++i];
                }
            }
            else if (arg.Equals("--subject-digest", StringComparison.OrdinalIgnoreCase) || arg.Equals("-d", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    subjectDigest = args[++i];
                }
            }
            else if (arg.Equals("--output", StringComparison.OrdinalIgnoreCase) || arg.Equals("-o", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    outputPath = args[++i];
                }
            }
            else if (arg.Equals("--predicate-output", StringComparison.OrdinalIgnoreCase) || arg.Equals("-p", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    predicateOutputPath = args[++i];
                }
            }
        }

        if (string.IsNullOrWhiteSpace(subjectName) || string.IsNullOrWhiteSpace(subjectDigest))
        {
            Console.Error.WriteLine("[TicketFlow.Guardian] Error: --subject-name and --subject-digest are required for SLSA provenance generation.");
            Console.WriteLine("Usage: dotnet run --project src/TicketFlow.Guardian -- slsa --subject-name <image:tag> --subject-digest <sha256:hash> [--output <path>] [--predicate-output <path>]");
            return 1;
        }

        predicateOutputPath ??= Path.Combine(
            Path.GetDirectoryName(outputPath) ?? "",
            "slsa-predicate.json");

        Console.WriteLine("[TicketFlow.Guardian] Generating SLSA Provenance v1.0 Statement & Predicate (P21 / T25)");
        Console.WriteLine($"  Subject Artifact  : {subjectName}");
        Console.WriteLine($"  Subject Digest    : {subjectDigest}");
        Console.WriteLine($"  Statement output  : {outputPath}");
        Console.WriteLine($"  Predicate output  : {predicateOutputPath}");

        var provenanceJson = _generator.GenerateProvenanceJson(subjectName, subjectDigest);
        var predicateJson = _generator.GeneratePredicateJson(subjectName, subjectDigest);

        var outputDir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
        if (!string.IsNullOrEmpty(outputDir) && !Directory.Exists(outputDir))
        {
            Directory.CreateDirectory(outputDir);
        }

        await File.WriteAllTextAsync(outputPath, provenanceJson);
        await File.WriteAllTextAsync(predicateOutputPath, predicateJson);

        Console.WriteLine($"[TicketFlow.Guardian] Successfully generated SLSA Provenance files:");
        Console.WriteLine($"  - Statement: {outputPath} (in-toto Statement v1)");
        Console.WriteLine($"  - Predicate: {predicateOutputPath} (SLSA predicate payload for cosign attest)");

        return 0;
    }
}
