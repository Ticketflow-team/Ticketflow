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
}
