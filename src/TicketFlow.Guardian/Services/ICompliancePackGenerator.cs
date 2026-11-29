namespace TicketFlow.Guardian.Services;

public interface ICompliancePackGenerator
{
    Task<string> GenerateCompliancePackAsync(
        string releaseVersion,
        string? repoRoot = null,
        string? outputDirectory = null);
}
