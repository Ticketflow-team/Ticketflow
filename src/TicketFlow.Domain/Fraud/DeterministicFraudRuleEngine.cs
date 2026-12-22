namespace TicketFlow.Domain.Fraud;

using System.Globalization;

/// <summary>
/// Authoritative, stateless deterministic anti-fraud scoring engine (DEV-24 / UC9 / T06 / T26 / T28).
/// Combines server-observed order telemetry with <see cref="FraudGraphMetrics"/> into a clamped
/// 0..100 score and an immutable <see cref="FraudDecision"/> (<c>ALLOW</c>, <c>CHALLENGE_MFA</c>, <c>DENY</c>).
/// </summary>
public static class DeterministicFraudRuleEngine
{
    public const int ChallengeMfaThreshold = 40;
    public const int DenyThreshold = 70;

    public static FraudEvaluationResult Evaluate(FraudOrderSignals signals, FraudGraphMetrics graphMetrics)
    {
        ArgumentNullException.ThrowIfNull(signals);
        ArgumentNullException.ThrowIfNull(graphMetrics);

        var hits = new List<FraudRuleHit>();
        var rawScore = 0;

        // 1. Purchase velocity bursts (single-account scalping / bot flood — T06).
        if (signals.OrdersInLastMinute >= 10)
        {
            AddHit(hits, ref rawScore, "HIGH_VELOCITY_CRITICAL", 50,
                $"Critical purchase velocity ({signals.OrdersInLastMinute} orders/min).");
        }
        else if (signals.OrdersInLastMinute >= 6)
        {
            AddHit(hits, ref rawScore, "HIGH_VELOCITY_BURST", 35,
                $"High purchase velocity burst ({signals.OrdersInLastMinute} orders/min).");
        }
        else if (signals.OrdersInLastMinute >= 3)
        {
            AddHit(hits, ref rawScore, "ELEVATED_VELOCITY", 20,
                $"Elevated purchase velocity ({signals.OrdersInLastMinute} orders/min).");
        }

        // 2. Bulk ticket hoarding.
        if (signals.TicketQuantity >= 15)
        {
            AddHit(hits, ref rawScore, "EXTREME_BULK_QUANTITY", 25,
                $"Extreme bulk order quantity ({signals.TicketQuantity} tickets).");
        }
        else if (signals.TicketQuantity >= 8)
        {
            AddHit(hits, ref rawScore, "HIGH_BULK_QUANTITY", 15,
                $"High bulk order quantity ({signals.TicketQuantity} tickets).");
        }

        // 3. Server-assessed IP reputation (VPN / datacenter / bot proxy).
        var clampedIpRisk = Math.Clamp(signals.IpRiskIndex, 0.0, 1.0);
        if (clampedIpRisk >= 0.85)
        {
            AddHit(hits, ref rawScore, "HIGH_RISK_IP", 30,
                $"High-risk IP reputation index ({clampedIpRisk.ToString("0.00", CultureInfo.InvariantCulture)}).");
        }
        else if (clampedIpRisk >= 0.60)
        {
            AddHit(hits, ref rawScore, "ELEVATED_RISK_IP", 15,
                $"Elevated IP reputation index ({clampedIpRisk.ToString("0.00", CultureInfo.InvariantCulture)}).");
        }

        // 4. Brand-new account immediately placing a multi-ticket order.
        if (signals.AccountAgeMinutes is >= 0 and < 15 && signals.TicketQuantity >= 4)
        {
            AddHit(hits, ref rawScore, "NEW_ACCOUNT_BULK_PURCHASE", 15,
                $"New account ({signals.AccountAgeMinutes} min old) buying {signals.TicketQuantity} tickets.");
        }

        // 5. Fraud graph collusion signals (multi-account scalping rings).
        if (graphMetrics.LinkedAccountsOnSamePayment >= 2)
        {
            AddHit(hits, ref rawScore, "SHARED_PAYMENT_RING", 35,
                $"Payment fingerprint shared across {graphMetrics.LinkedAccountsOnSamePayment} distinct accounts.");
        }

        if (graphMetrics.LinkedAccountsOnSameDevice >= 3)
        {
            AddHit(hits, ref rawScore, "SHARED_DEVICE_RING", 30,
                $"Device fingerprint shared across {graphMetrics.LinkedAccountsOnSameDevice} distinct accounts.");
        }

        if (graphMetrics.LinkedAccountsOnSameIp >= 4)
        {
            AddHit(hits, ref rawScore, "SHARED_IP_CLUSTER", 20,
                $"IP address shared across {graphMetrics.LinkedAccountsOnSameIp} distinct accounts.");
        }

        if (graphMetrics.ConnectedClusterSize >= 4)
        {
            AddHit(hits, ref rawScore, "MULTI_HOP_COLLUSION_RING", 25,
                $"Multi-hop collusion graph links {graphMetrics.ConnectedClusterSize} distinct accounts.");
        }

        var clampedScore = Math.Clamp(rawScore, 0, 100);
        var decision = clampedScore switch
        {
            >= DenyThreshold => FraudDecision.Deny,
            >= ChallengeMfaThreshold => FraudDecision.ChallengeMfa,
            _ => FraudDecision.Allow
        };

        var explanation = BuildDeterministicExplanation(decision, clampedScore, hits);

        return new FraudEvaluationResult(
            OrderId: signals.OrderId,
            Score: clampedScore,
            Decision: decision,
            TriggeredRules: hits,
            GraphMetrics: graphMetrics,
            DeterministicExplanation: explanation);
    }

    private static void AddHit(List<FraudRuleHit> hits, ref int score, string code, int weight, string reason)
    {
        score += weight;
        hits.Add(new FraudRuleHit(code, weight, reason));
    }

    private static string BuildDeterministicExplanation(
        FraudDecision decision,
        int score,
        List<FraudRuleHit> hits)
    {
        var canonical = decision.ToCanonicalString();
        if (hits.Count == 0)
        {
            return $"Decision {canonical} (score {score}/100): no deterministic fraud rules triggered.";
        }

        var codes = string.Join(", ", hits.Select(h => h.RuleCode));
        return $"Decision {canonical} (score {score}/100). Triggered rules: {codes}.";
    }
}
