namespace TicketFlow.Application.Ai;

using TicketFlow.Domain.Common;
using TicketFlow.Domain.Fraud;

/// <summary>
/// Server-side command for running UC9 anti-fraud assessment on an order (DEV-24).
/// Raw telemetry identifiers are pseudonymized before entering the graph or leaving the API boundary.
/// </summary>
public sealed record AssessOrderFraudCommand(
    Guid OrderId,
    string BuyerId,
    int TicketQuantity,
    long AmountCents,
    int OrdersInLastMinute,
    int AccountAgeMinutes,
    double IpRiskIndex,
    string? RawIpAddress = null,
    string? RawDeviceFingerprint = null,
    string? RawPaymentFingerprint = null,
    string? BehaviorNote = null,
    bool PersistResult = true);

/// <summary>
/// Explicit output DTO returned by UC9 anti-fraud assessment (never exposes raw EF entities).
/// </summary>
public sealed record FraudAssessmentDto(
    Guid OrderId,
    int Score,
    string Decision,
    string Explanation,
    bool UsedAiExplanation,
    IReadOnlyList<string> TriggeredRules,
    FraudGraphMetrics GraphMetrics);

/// <summary>
/// Explicit read-only DTO for querying a persisted <see cref="FraudScore"/> by order ID.
/// </summary>
public sealed record FraudScoreSummaryDto(
    Guid OrderId,
    int Score,
    string Decision,
    string Explanation);

/// <summary>
/// UC9 Anti-Fraud application service: graph + deterministic rules decide, LLM explains only (DEV-24).
/// </summary>
public interface IFraudAssessmentService
{
    Task<Result<FraudAssessmentDto>> AssessAsync(AssessOrderFraudCommand command, CancellationToken ct = default);

    Task<FraudScoreSummaryDto?> GetScoreAsync(Guid orderId, CancellationToken ct = default);
}
