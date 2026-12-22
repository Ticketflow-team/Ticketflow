namespace TicketFlow.Domain.Fraud;

/// <summary>
/// Server-observed, pseudonymized signals for evaluating an order's fraud risk (DEV-24 / UC9).
/// Identifiers such as account, IP, device, and payment fingerprints MUST be hashed before
/// entering the graph or leaving the trust boundary (T27 / OWASP LLM02).
/// </summary>
public sealed record FraudOrderSignals(
    Guid OrderId,
    string BuyerAccountHash,
    int TicketQuantity,
    long AmountCents,
    int OrdersInLastMinute,
    int AccountAgeMinutes,
    double IpRiskIndex,
    string? IpHash = null,
    string? DeviceFingerprintHash = null,
    string? PaymentFingerprintHash = null);

/// <summary>
/// Structural collusion metrics computed by <see cref="FraudGraphAnalyzer"/> over the sliding window.
/// </summary>
public sealed record FraudGraphMetrics(
    int LinkedAccountsOnSameIp,
    int LinkedAccountsOnSameDevice,
    int LinkedAccountsOnSamePayment,
    int ConnectedClusterSize)
{
    public static FraudGraphMetrics Empty { get; } = new(0, 0, 0, 1);
}

/// <summary>
/// Single deterministic rule trigger contributing to the fraud score.
/// </summary>
public sealed record FraudRuleHit(string RuleCode, int Weight, string Reason);

/// <summary>
/// Immutable, authoritative output of the deterministic anti-fraud engine (DEV-24 / T26 / T28).
/// Once produced, <see cref="Score"/> and <see cref="Decision"/> cannot be altered by any LLM response.
/// </summary>
public sealed record FraudEvaluationResult(
    Guid OrderId,
    int Score,
    FraudDecision Decision,
    IReadOnlyList<FraudRuleHit> TriggeredRules,
    FraudGraphMetrics GraphMetrics,
    string DeterministicExplanation)
{
    public const int MaxExplanationLength = 2048;

    /// <summary>
    /// Materializes a persisted <see cref="FraudScore"/> entity locking the deterministic
    /// <see cref="Score"/> and <see cref="Decision"/> while accepting an optional bounded explanation.
    /// </summary>
    public FraudScore ToEntity(string? explanationOverride = null)
    {
        var explanation = string.IsNullOrWhiteSpace(explanationOverride)
            ? DeterministicExplanation
            : explanationOverride.Trim();

        if (explanation.Length > MaxExplanationLength)
        {
            explanation = explanation[..MaxExplanationLength];
        }

        return new FraudScore
        {
            OrderId = OrderId,
            Score = Score,
            Decision = Decision.ToCanonicalString(),
            Explanation = explanation
        };
    }
}
