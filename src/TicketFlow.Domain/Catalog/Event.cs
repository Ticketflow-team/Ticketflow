namespace TicketFlow.Domain.Catalog;

using System.Diagnostics.CodeAnalysis;
using TicketFlow.Domain.Common;

[SuppressMessage("Naming", "CA1716:Identifiers should not match keywords", Justification = "Domain entity Event defined in DEV-01")]
public sealed class Event : BaseEntity
{
    public string OrganizerId { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateTimeOffset StartsAt { get; set; }
    public EventStatus Status { get; set; } = EventStatus.Draft;

    public ICollection<TicketType> TicketTypes { get; init; } = [];
}
