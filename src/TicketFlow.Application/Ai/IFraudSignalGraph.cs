namespace TicketFlow.Application.Ai;

using TicketFlow.Domain.Fraud;

/// <summary>
/// Application port for the sliding-window anti-fraud collusion graph (DEV-24 / UC9).
/// Receives ONLY pseudonymized node hashes (never raw IPs, user IDs, or payment PANs).
/// </summary>
public interface IFraudSignalGraph
{
    FraudGraphMetrics RecordAndAnalyze(
        string buyerAccountHash,
        string? ipHash,
        string? deviceFingerprintHash,
        string? paymentFingerprintHash,
        DateTimeOffset observedAtUtc);
}
