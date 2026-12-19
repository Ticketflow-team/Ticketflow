namespace TicketFlow.Domain.Ordering;

public sealed class WebhookEvent
{
    public string ExternalId { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public DateTimeOffset ReceivedAt { get; set; }
    public bool Processed { get; set; }
}
