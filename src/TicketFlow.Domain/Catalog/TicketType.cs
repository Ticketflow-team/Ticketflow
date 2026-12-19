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

    public int AvailableQuantity => Math.Max(0, Quantity - SoldCount);

    public Money UnitPrice => new(PriceCents, Currency);

    /// <summary>
    /// Réserve des billets de manière atomique côté domaine (anti-survente T07).
    /// </summary>
    public Result Reserve(int count)
    {
        if (count <= 0)
        {
            return Result.Fail("INVALID_QUANTITY", "Quantity must be greater than zero.");
        }

        if (SoldCount + count > Quantity)
        {
            return Result.Fail("INSUFFICIENT_INVENTORY", "Not enough tickets available.");
        }

        SoldCount += count;
        return Result.Ok();
    }

    public Result Release(int count)
    {
        if (count <= 0)
        {
            return Result.Fail("INVALID_QUANTITY", "Quantity must be greater than zero.");
        }

        if (SoldCount - count < 0)
        {
            return Result.Fail("INVALID_RELEASE", "Cannot release more tickets than sold.");
        }

        SoldCount -= count;
        return Result.Ok();
    }
}
