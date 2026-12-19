namespace TicketFlow.Domain.Ticketing;

using TicketFlow.Domain.Common;

public sealed class Ticket : BaseEntity
{
    public Guid OrderId { get; set; }
    public string OwnerId { get; set; } = string.Empty;
    public string SigningKeyId { get; set; } = string.Empty;
    public TicketStatus Status { get; set; } = TicketStatus.Valid;
    public string RotationSecret { get; set; } = string.Empty;
    public DateTimeOffset IssuedAt { get; set; }

    public ICollection<TicketScan> Scans { get; init; } = [];

    /// <summary>
    /// Valide et consomme le billet (anti double-scan T25).
    /// </summary>
    public Result MarkUsed()
    {
        if (Status == TicketStatus.Used)
        {
            return Result.Fail("TICKET_ALREADY_USED", "Ticket has already been scanned and used.");
        }

        if (Status == TicketStatus.Cancelled)
        {
            return Result.Fail("TICKET_CANCELLED", "Cancelled ticket cannot be used.");
        }

        Status = TicketStatus.Used;
        return Result.Ok();
    }

    public Result Cancel()
    {
        if (Status == TicketStatus.Used)
        {
            return Result.Fail("TICKET_ALREADY_USED", "Used ticket cannot be cancelled.");
        }

        Status = TicketStatus.Cancelled;
        return Result.Ok();
    }
}
