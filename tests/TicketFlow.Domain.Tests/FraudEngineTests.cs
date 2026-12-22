namespace TicketFlow.Domain.Tests;

using TicketFlow.Domain.Fraud;

/// <summary>
/// DEV-24 / UC9 — Unit tests for the deterministic anti-fraud rule engine and
/// multi-hop BFS collusion graph analyzer in <c>TicketFlow.Domain.Fraud</c>.
/// </summary>
public sealed class FraudEngineTests
{
    [Fact]
    public void Evaluate_LegitimateBuyer_ReturnsZeroScoreAndAllow()
    {
        var signals = new FraudOrderSignals(
            OrderId: Guid.CreateVersion7(),
            BuyerAccountHash: FraudGraphAnalyzer.PseudonymizeNode("acct", "honest-buyer-1"),
            TicketQuantity: 2,
            AmountCents: 12000,
            OrdersInLastMinute: 1,
            AccountAgeMinutes: 43200,
            IpRiskIndex: 0.05);

        var result = DeterministicFraudRuleEngine.Evaluate(signals, FraudGraphMetrics.Empty);

        Assert.Equal(0, result.Score);
        Assert.Equal(FraudDecision.Allow, result.Decision);
        Assert.Empty(result.TriggeredRules);
        Assert.Contains("ALLOW", result.DeterministicExplanation, StringComparison.Ordinal);
    }

    [Fact]
    public void Evaluate_ModerateRiskSignals_ReturnsChallengeMfa()
    {
        var signals = new FraudOrderSignals(
            OrderId: Guid.CreateVersion7(),
            BuyerAccountHash: FraudGraphAnalyzer.PseudonymizeNode("acct", "medium-buyer"),
            TicketQuantity: 9,
            AmountCents: 45000,
            OrdersInLastMinute: 3,
            AccountAgeMinutes: 10,
            IpRiskIndex: 0.20);

        // Velocity(20) + Bulk(15) + NewAccountBulk(15) = 50 -> CHALLENGE_MFA (40..69).
        var result = DeterministicFraudRuleEngine.Evaluate(signals, FraudGraphMetrics.Empty);

        Assert.Equal(50, result.Score);
        Assert.Equal(FraudDecision.ChallengeMfa, result.Decision);
        Assert.Equal(3, result.TriggeredRules.Count);
    }

    [Fact]
    public void Evaluate_CriticalScalperBurst_ClampsScoreAt100AndReturnsDeny()
    {
        var signals = new FraudOrderSignals(
            OrderId: Guid.CreateVersion7(),
            BuyerAccountHash: FraudGraphAnalyzer.PseudonymizeNode("acct", "scalper-bot"),
            TicketQuantity: 20,
            AmountCents: 200000,
            OrdersInLastMinute: 15,
            AccountAgeMinutes: 2,
            IpRiskIndex: 0.95);

        var graphMetrics = new FraudGraphMetrics(
            LinkedAccountsOnSameIp: 5,
            LinkedAccountsOnSameDevice: 4,
            LinkedAccountsOnSamePayment: 3,
            ConnectedClusterSize: 6);

        var result = DeterministicFraudRuleEngine.Evaluate(signals, graphMetrics);

        Assert.Equal(100, result.Score);
        Assert.Equal(FraudDecision.Deny, result.Decision);
        Assert.Contains(result.TriggeredRules, r => r.RuleCode == "HIGH_VELOCITY_CRITICAL");
        Assert.Contains(result.TriggeredRules, r => r.RuleCode == "MULTI_HOP_COLLUSION_RING");
    }

    [Fact]
    public void FraudGraphAnalyzer_MultiHopBfs_DetectsScalpingRingAcrossRotatedIpsAndDevices()
    {
        var graph = new FraudGraphAnalyzer();
        var now = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);
        var window = TimeSpan.FromHours(24);

        var dev1 = FraudGraphAnalyzer.PseudonymizeNode("dev", "laptop-scalper-1");
        var ip2 = FraudGraphAnalyzer.PseudonymizeNode("ip", "198.51.100.22");
        var pay3 = FraudGraphAnalyzer.PseudonymizeNode("pay", "card-fp-999");

        // 4 distinct accounts each buying slowly, linked via multi-hop shared edges:
        // acct1 --(dev1)-- acct2 --(ip2)-- acct3 --(pay3)-- acct4
        graph.RecordAndAnalyze(FraudGraphAnalyzer.PseudonymizeNode("acct", "u1"), "ip:a", dev1, "pay:a", now, window);
        graph.RecordAndAnalyze(FraudGraphAnalyzer.PseudonymizeNode("acct", "u2"), ip2, dev1, "pay:b", now.AddMinutes(1), window);
        graph.RecordAndAnalyze(FraudGraphAnalyzer.PseudonymizeNode("acct", "u3"), ip2, "dev:c", pay3, now.AddMinutes(2), window);

        var metricsForAcct4 = graph.RecordAndAnalyze(
            FraudGraphAnalyzer.PseudonymizeNode("acct", "u4"),
            "ip:d",
            "dev:d",
            pay3,
            now.AddMinutes(3),
            window);

        Assert.Equal(2, metricsForAcct4.LinkedAccountsOnSamePayment);
        Assert.Equal(4, metricsForAcct4.ConnectedClusterSize);

        // Even though u4 buys only 2 tickets slowly, the collusion ring pushes it to CHALLENGE_MFA (35 + 25 = 60).
        var slowSignals = new FraudOrderSignals(
            OrderId: Guid.CreateVersion7(),
            BuyerAccountHash: FraudGraphAnalyzer.PseudonymizeNode("acct", "u4"),
            TicketQuantity: 2,
            AmountCents: 10000,
            OrdersInLastMinute: 1,
            AccountAgeMinutes: 5000,
            IpRiskIndex: 0.10);

        var evaluation = DeterministicFraudRuleEngine.Evaluate(slowSignals, metricsForAcct4);

        Assert.Equal(60, evaluation.Score);
        Assert.Equal(FraudDecision.ChallengeMfa, evaluation.Decision);
        Assert.Contains(evaluation.TriggeredRules, r => r.RuleCode == "SHARED_PAYMENT_RING");
        Assert.Contains(evaluation.TriggeredRules, r => r.RuleCode == "MULTI_HOP_COLLUSION_RING");
    }

    [Fact]
    public void FraudGraphAnalyzer_SlidingWindow_EvictsExpiredObservations()
    {
        var graph = new FraudGraphAnalyzer();
        var window = TimeSpan.FromHours(1);
        var t0 = new DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero);
        var sharedDevice = FraudGraphAnalyzer.PseudonymizeNode("dev", "shared-kiosk");

        graph.RecordAndAnalyze(FraudGraphAnalyzer.PseudonymizeNode("acct", "old-1"), null, sharedDevice, null, t0, window);
        graph.RecordAndAnalyze(FraudGraphAnalyzer.PseudonymizeNode("acct", "old-2"), null, sharedDevice, null, t0.AddMinutes(5), window);

        // Two hours later, old observations are outside the 1-hour sliding window.
        var freshMetrics = graph.RecordAndAnalyze(
            FraudGraphAnalyzer.PseudonymizeNode("acct", "new-3"),
            null,
            sharedDevice,
            null,
            t0.AddHours(2),
            window);

        Assert.Equal(1, freshMetrics.LinkedAccountsOnSameDevice);
        Assert.Equal(1, freshMetrics.ConnectedClusterSize);
    }

    [Fact]
    public void ToEntity_LocksScoreAndDecision_AndTruncatesOversizedExplanation()
    {
        var signals = new FraudOrderSignals(
            OrderId: Guid.CreateVersion7(),
            BuyerAccountHash: "acct:1234",
            TicketQuantity: 20,
            AmountCents: 100000,
            OrdersInLastMinute: 12,
            AccountAgeMinutes: 5,
            IpRiskIndex: 0.9);

        var eval = DeterministicFraudRuleEngine.Evaluate(signals, FraudGraphMetrics.Empty);
        var hugeExplanation = new string('X', 3000);

        var entity = eval.ToEntity(hugeExplanation);

        Assert.Equal(eval.OrderId, entity.OrderId);
        Assert.Equal(eval.Score, entity.Score);
        Assert.Equal("DENY", entity.Decision);
        Assert.Equal(FraudEvaluationResult.MaxExplanationLength, entity.Explanation.Length);
    }
}
