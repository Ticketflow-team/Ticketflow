namespace TicketFlow.Application.Abstractions;

public interface IAuditLog
{
    Task AppendAsync(
        string actor,
        string action,
        string entityType,
        string entityId,
        object data,
        CancellationToken ct = default);
}
