namespace TicketFlow.Domain.Fraud;

/// <summary>
/// Authoritative server-side anti-fraud decision computed exclusively by deterministic
/// C# rules and graph analysis (DEV-24 / UC9 / T26 / T28). Never dictated by an LLM.
/// </summary>
public enum FraudDecision
{
    Allow,
    ChallengeMfa,
    Deny
}

public static class FraudDecisionExtensions
{
    public static string ToCanonicalString(this FraudDecision decision) => decision switch
    {
        FraudDecision.Allow => "ALLOW",
        FraudDecision.ChallengeMfa => "CHALLENGE_MFA",
        FraudDecision.Deny => "DENY",
        _ => "DENY" // Fail-closed on unknown enum values
    };
}
