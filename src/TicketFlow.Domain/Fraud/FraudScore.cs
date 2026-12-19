namespace TicketFlow.Domain.Fraud;

public sealed class FraudScore
{
    public Guid OrderId { get; set; }
    public int Score { get; set; }
    public string Decision { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
}
