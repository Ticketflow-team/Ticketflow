namespace TicketFlow.Guardian.Services;

public interface ISlsaProvenanceGenerator
{
    string GenerateProvenanceJson(
        string subjectName,
        string subjectDigest,
        string? repo = null,
        string? commitSha = null,
        string? refName = null,
        string? runId = null);

    string GeneratePredicateJson(
        string subjectName,
        string subjectDigest,
        string? repo = null,
        string? commitSha = null,
        string? refName = null,
        string? runId = null);
}
