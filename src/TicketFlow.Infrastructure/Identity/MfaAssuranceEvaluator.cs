namespace TicketFlow.Infrastructure.Identity;

using System.Security.Claims;
using System.Text.Json;

/// <summary>
/// Evaluates MFA / phishing-resistant authentication assurance from Keycloak JWT claims
/// (<c>amr</c> and <c>acr</c>) for WebAuthn passkeys and TOTP fallback (DEV-09 / T01 / T18).
/// </summary>
public sealed record MfaAssuranceResult(
    bool IsMfaSatisfied,
    bool IsPhishingResistant,
    string Method);

public interface IMfaAssuranceEvaluator
{
    MfaAssuranceResult Evaluate(ClaimsPrincipal? principal);
}

public sealed class MfaAssuranceEvaluator : IMfaAssuranceEvaluator
{
    public const string AmrClaim = "amr";
    public const string AcrClaim = "acr";

    private static readonly HashSet<string> PhishingResistantMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "hwk",
        "webauthn",
        "passkey",
        "fido2",
        "pop"
    };

    private static readonly HashSet<string> TotpFallbackMethods = new(StringComparer.OrdinalIgnoreCase)
    {
        "otp",
        "totp",
        "mfa"
    };

    private static readonly HashSet<string> ElevatedAcrValues = new(StringComparer.OrdinalIgnoreCase)
    {
        "2",
        "3",
        "gold",
        "silver",
        "urn:mace:incommon:iap:silver",
        "urn:ticketflow:loa:mfa",
        "urn:ticketflow:loa:passkey"
    };

    public MfaAssuranceResult Evaluate(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return new MfaAssuranceResult(false, false, "unauthenticated");
        }

        var amrValues = ExtractAmrValues(principal);
        if (amrValues.Any(PhishingResistantMethods.Contains))
        {
            return new MfaAssuranceResult(true, true, "webauthn");
        }

        if (amrValues.Any(TotpFallbackMethods.Contains))
        {
            return new MfaAssuranceResult(true, false, "totp");
        }

        var acr = principal.FindFirst(AcrClaim)?.Value?.Trim();
        if (!string.IsNullOrEmpty(acr) && ElevatedAcrValues.Contains(acr))
        {
            var phishingResistant = acr.Contains("passkey", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(acr, "gold", StringComparison.OrdinalIgnoreCase) ||
                                    string.Equals(acr, "3", StringComparison.Ordinal);
            return new MfaAssuranceResult(true, phishingResistant, phishingResistant ? "webauthn" : "totp");
        }

        return new MfaAssuranceResult(false, false, "pwd");
    }

    private static List<string> ExtractAmrValues(ClaimsPrincipal principal)
    {
        var values = new List<string>();
        foreach (var claim in principal.FindAll(AmrClaim))
        {
            var raw = claim.Value.Trim();
            if (string.IsNullOrEmpty(raw))
            {
                continue;
            }

            if (raw.StartsWith('['))
            {
                try
                {
                    using var doc = JsonDocument.Parse(raw);
                    if (doc.RootElement.ValueKind == JsonValueKind.Array)
                    {
                        foreach (var el in doc.RootElement.EnumerateArray())
                        {
                            if (el.ValueKind == JsonValueKind.String && !string.IsNullOrWhiteSpace(el.GetString()))
                            {
                                values.Add(el.GetString()!.Trim());
                            }
                        }
                    }
                }
                catch (JsonException)
                {
                    // Fail-closed: malformed amr claim grants no MFA assurance.
                }
            }
            else
            {
                values.Add(raw);
            }
        }

        return values;
    }
}
