namespace TicketFlow.Guardian.Commands;

using TicketFlow.Guardian.Services;

public class ComplianceCommand
{
    private readonly ICompliancePackGenerator _generator;

    public ComplianceCommand(ICompliancePackGenerator? generator = null)
    {
        _generator = generator ?? new CompliancePackGenerator();
    }

    public async Task<int> ExecuteAsync(string[] args)
    {
        string? releaseVersion = null;
        string? repoRoot = null;
        string? outputDirectory = null;

        for (var i = 0; i < args.Length; i++)
        {
            var arg = args[i];
            if (arg.Equals("--release", StringComparison.OrdinalIgnoreCase) || arg.Equals("-r", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    releaseVersion = args[++i];
                }
            }
            else if (arg.Equals("--repo-root", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    repoRoot = args[++i];
                }
            }
            else if (arg.Equals("--output", StringComparison.OrdinalIgnoreCase) || arg.Equals("-o", StringComparison.OrdinalIgnoreCase) || arg.Equals("--output-dir", StringComparison.OrdinalIgnoreCase))
            {
                if (i + 1 < args.Length)
                {
                    outputDirectory = args[++i];
                }
            }
        }

        releaseVersion ??= Environment.GetEnvironmentVariable("GITHUB_REF_NAME") ?? "v1.0.0";

        Console.WriteLine("==========================================================");
        Console.WriteLine(" TicketFlow Guardian — Continuous Compliance Pack (P23)  ");
        Console.WriteLine(" Standards: EU CRA (Art. 10/14) & PCI-DSS v4.0 (Req 6.4.3)");
        Console.WriteLine("==========================================================");

        try
        {
            var targetDir = await _generator.GenerateCompliancePackAsync(releaseVersion, repoRoot, outputDirectory);
            Console.WriteLine($"[TicketFlow.Guardian] Compliance Pack successfully assembled at: {targetDir}");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"[TicketFlow.Guardian] Error generating compliance pack: {ex.Message}");
            return 1;
        }
    }
}
