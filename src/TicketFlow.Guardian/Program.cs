using TicketFlow.Guardian.Commands;

Console.WriteLine("=================================================");
Console.WriteLine(" TicketFlow Guardian CLI — Security Orchestrator ");
Console.WriteLine("=================================================");

if (args.Length == 0 || args[0].Equals("--help", StringComparison.OrdinalIgnoreCase) || args[0].Equals("-h", StringComparison.OrdinalIgnoreCase))
{
    PrintUsage();
    return 0;
}

var commandName = args[0].ToLowerInvariant();

switch (commandName)
{
    case "enrich":
        var enrichCommand = new EnrichCommand();
        return await enrichCommand.ExecuteAsync(args);

    case "cbom":
        var cbomCommand = new CbomCommand();
        return await cbomCommand.ExecuteAsync(args);

    case "aibom":
        var aibomCommand = new AibomCommand();
        return await aibomCommand.ExecuteAsync(args);

    case "slsa":
        var slsaCommand = new SlsaCommand();
        return await slsaCommand.ExecuteAsync(args);

    case "compliance":
        var complianceCommand = new ComplianceCommand();
        return await complianceCommand.ExecuteAsync(args);

    case "--version":
    case "-v":
        Console.WriteLine("TicketFlow.Guardian v1.0.0 (NET 10.0)");
        return 0;

    default:
        Console.Error.WriteLine($"Unknown command: '{args[0]}'");
        PrintUsage();
        return 1;
}

static void PrintUsage()
{
    Console.WriteLine("Usage: dotnet run --project src/TicketFlow.Guardian -- <command> [options]");
    Console.WriteLine();
    Console.WriteLine("Commands:");
    Console.WriteLine("  enrich <osv-report.json> [--output <output.json>] [--repo-root <path>]");
    Console.WriteLine("    Enriches OSV-Scanner findings with CISA KEV status, FIRST.org EPSS scores,");
    Console.WriteLine("    and codebase reachability analysis for the OPA Risk Gate (P14).");
    Console.WriteLine("  cbom [--output <output.json>] [--repo-root <path>]");
    Console.WriteLine("    Generates CycloneDX 1.6 Cryptography Bill of Materials (CBOM).");
    Console.WriteLine("  aibom [--output <output.json>]");
    Console.WriteLine("    Generates CycloneDX 1.6 AI / Machine Learning Bill of Materials (AIBOM).");
    Console.WriteLine("  slsa --subject-name <image:tag> --subject-digest <sha256:hash> [--output <path>]");
    Console.WriteLine("    Generates in-toto Statement v1 with SLSA v1.0 provenance predicate (P21 / T25).");
    Console.WriteLine("  compliance [--release <vX.Y.Z>] [--output-dir <path>]");
    Console.WriteLine("    Generates automated Continuous Compliance Pack for EU CRA & PCI-DSS v4.0 (P23).");
    Console.WriteLine();
    Console.WriteLine("Options:");
    Console.WriteLine("  --help, -h       Show this help message");
    Console.WriteLine("  --version, -v    Show CLI version");
}
