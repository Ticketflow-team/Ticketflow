namespace TicketFlow.Domain.Common;

/// <summary>
/// Base entity with a time-ordered GUID v7 primary key.
/// </summary>
public abstract class BaseEntity
{
    public Guid Id { get; init; } = Guid.CreateVersion7();
}
