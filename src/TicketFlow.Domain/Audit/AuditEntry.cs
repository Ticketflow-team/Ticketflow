namespace TicketFlow.Domain.Audit;

public sealed class AuditEntry
{
    public long Seq { get; set; }
    public DateTimeOffset Timestamp { get; set; }
    public string Actor { get; set; } = string.Empty;
    public string Action { get; set; } = string.Empty;
    public string EntityType { get; set; } = string.Empty;
    public string EntityId { get; set; } = string.Empty;
    public string PayloadJson { get; set; } = "{}";
    public string PrevHash { get; set; } = string.Empty;
    public string Hash { get; set; } = string.Empty;
}
