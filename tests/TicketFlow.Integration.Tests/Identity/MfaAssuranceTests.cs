namespace TicketFlow.Integration.Tests.Identity;

using System.Security.Claims;
using System.Text.Json;
using TicketFlow.Infrastructure.Identity;

public class MfaAssuranceTests
{
    private readonly MfaAssuranceEvaluator _evaluator = new();

    [Fact]
    public void Evaluate_WebAuthnPasskeyAmr_IsPhishingResistant()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim("sub", "admin-1"),
                new Claim("amr", "[\"pwd\",\"hwk\"]", "JSON")
            ],
            authenticationType: "Bearer");

        var result = _evaluator.Evaluate(new ClaimsPrincipal(identity));

        Assert.True(result.IsMfaSatisfied);
        Assert.True(result.IsPhishingResistant);
        Assert.Equal("webauthn", result.Method);
    }

    [Fact]
    public void Evaluate_TotpFallbackAmr_SatisfiesMfaWithoutPhishingResistance()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim("sub", "user-1"),
                new Claim("amr", "[\"pwd\",\"otp\"]", "JSON")
            ],
            authenticationType: "Bearer");

        var result = _evaluator.Evaluate(new ClaimsPrincipal(identity));

        Assert.True(result.IsMfaSatisfied);
        Assert.False(result.IsPhishingResistant);
        Assert.Equal("totp", result.Method);
    }

    [Fact]
    public void Evaluate_PasswordOnlyOrMalformedAmr_FailsClosed()
    {
        var pwdOnly = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "user-1"), new Claim("amr", "[\"pwd\"]", "JSON")],
            authenticationType: "Bearer"));
        Assert.False(_evaluator.Evaluate(pwdOnly).IsMfaSatisfied);

        var malformed = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", "user-1"), new Claim("amr", "[invalid", "JSON")],
            authenticationType: "Bearer"));
        Assert.False(_evaluator.Evaluate(malformed).IsMfaSatisfied);
    }

    [Fact]
    public void SanitizedKeycloakRealm_EnforcesHardenedWebAuthnAndTotpFallback()
    {
        var repoRoot = FindRepoRoot();
        var realmPath = Path.Combine(repoRoot, "keycloak", "ticketflow-realm.sanitized.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(realmPath));
        var root = doc.RootElement;

        Assert.Equal("TicketFlow Browser 2FA", root.GetProperty("browserFlow").GetString());
        Assert.Equal("TicketFlow Guardian", root.GetProperty("webAuthnPolicyRpEntityName").GetString());
        Assert.Equal("Yes", root.GetProperty("webAuthnPolicyRequireResidentKey").GetString());
        Assert.Equal("required", root.GetProperty("webAuthnPolicyUserVerificationRequirement").GetString());
        Assert.Equal("TicketFlow Guardian", root.GetProperty("webAuthnPolicyPasswordlessRpEntityName").GetString());
        Assert.Equal("Yes", root.GetProperty("webAuthnPolicyPasswordlessRequireResidentKey").GetString());
        Assert.Equal("required", root.GetProperty("webAuthnPolicyPasswordlessUserVerificationRequirement").GetString());
        Assert.Equal("totp", root.GetProperty("otpPolicyType").GetString());
        Assert.Equal("false", root.GetProperty("attributes").GetProperty("realmReusableOtpCode").GetString());
    }

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
