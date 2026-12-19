namespace TicketFlow.Domain.Ordering;

using TicketFlow.Domain.Common;

public sealed class OrderItem : BaseEntity
{
    public Guid OrderId { get; set; }
    public Guid TicketTypeId { get; set; }
    public int Quantity { get; set; }
    public long UnitPriceCents { get; set; }

    public Order? Order { get; set; }
}
