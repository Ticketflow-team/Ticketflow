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

    public Result Publish()
    {
        if (Status != EventStatus.Draft)
        {
            return Result.Fail("EVENT_INVALID_STATE", $"Cannot publish event in state {Status}.");
        }

        if (string.IsNullOrWhiteSpace(Title))
        {
            return Result.Fail("EVENT_TITLE_REQUIRED", "Event title is required before publishing.");
        }

        Status = EventStatus.Published;
        return Result.Ok();
    }

    public Result Cancel()
    {
        if (Status == EventStatus.Cancelled)
        {
            return Result.Fail("EVENT_ALREADY_CANCELLED", "Event is already cancelled.");
        }

        Status = EventStatus.Cancelled;
        return Result.Ok();
    }
}
