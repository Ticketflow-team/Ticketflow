namespace TicketFlow.Domain.Ticketing;

using TicketFlow.Domain.Common;

public sealed class TicketScan : BaseEntity
{
    public Guid TicketId { get; set; }
    public string ControllerId { get; set; } = string.Empty;
    public DateTimeOffset ScannedAt { get; set; }
    public ScanResult Result { get; set; }

    public Ticket? Ticket { get; set; }
}
