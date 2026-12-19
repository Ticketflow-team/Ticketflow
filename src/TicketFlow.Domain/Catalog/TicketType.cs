namespace TicketFlow.Domain.Catalog;

using TicketFlow.Domain.Common;

public sealed class TicketType : BaseEntity
{
    public Guid EventId { get; set; }
    public string Name { get; set; } = string.Empty;
    public long PriceCents { get; set; }
    public string Currency { get; set; } = "MAD";
    public int Quantity { get; set; }
    public int SoldCount { get; set; }

    public Event? Event { get; set; }
}
