namespace TicketFlow.Integration.Tests.Identity;

using System.Security.Claims;
using System.Text.Json;
using TicketFlow.Application.Identity;
using TicketFlow.Infrastructure.Identity;

public class KeycloakIdentityTests
{
    [Fact]
    public void NormalizeRole_MapsLegacyCustomerToClient_AndFiltersUnknownRoles()
    {
        Assert.Equal(IdentityConstants.ClientRole, IdentityConstants.NormalizeRole("customer"));
        Assert.Equal(IdentityConstants.ClientRole, IdentityConstants.NormalizeRole("CUSTOMER"));
        Assert.Equal(IdentityConstants.ClientRole, IdentityConstants.NormalizeRole("client"));
        Assert.Equal(IdentityConstants.OrganizerRole, IdentityConstants.NormalizeRole("organizer"));
        Assert.Equal(IdentityConstants.ControllerRole, IdentityConstants.NormalizeRole("controller"));
        Assert.Equal(IdentityConstants.AdminRole, IdentityConstants.NormalizeRole("admin"));
        Assert.Null(IdentityConstants.NormalizeRole("default-roles-ticketflow"));
        Assert.Null(IdentityConstants.NormalizeRole("offline_access"));
        Assert.Null(IdentityConstants.NormalizeRole("super-admin"));
        Assert.Null(IdentityConstants.NormalizeRole("  "));
        Assert.Null(IdentityConstants.NormalizeRole(null));
    }

    [Fact]
    public void ExtractUserIdAndRoles_UnauthenticatedPrincipal_ReturnsNullAndEmpty()
    {
        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.Null(KeycloakClaimsExtractor.ExtractUserId(anonymous));
        Assert.Null(KeycloakClaimsExtractor.ExtractJwtId(anonymous));
        Assert.Null(KeycloakClaimsExtractor.ExtractExpirationUtc(anonymous));
        Assert.Empty(KeycloakClaimsExtractor.ExtractRoles(anonymous, "ticketflow-api"));
    }

    [Fact]
    public void ExtractClaims_ValidKeycloakPrincipal_NormalizesAndFiltersRoles()
    {
        var exp = DateTimeOffset.UtcNow.AddMinutes(5).ToUnixTimeSeconds();
        var identity = new ClaimsIdentity(
            [
                new Claim(IdentityConstants.SubjectClaim, "user-123-sub"),
                new Claim(IdentityConstants.JwtIdClaim, "jti-abc-456"),
                new Claim(IdentityConstants.ExpirationClaim, exp.ToString(System.Globalization.CultureInfo.InvariantCulture)),
                new Claim(
                    IdentityConstants.RealmAccessClaim,
                    "{\"roles\":[\"customer\",\"default-roles-ticketflow\",\"offline_access\"]}"),
                new Claim(
                    IdentityConstants.ResourceAccessClaim,
                    "{\"ticketflow-api\":{\"roles\":[\"controller\",\"organizer\"]},\"other-client\":{\"roles\":[\"admin\"]}}")
            ],
            authenticationType: "Bearer");

        var principal = new ClaimsPrincipal(identity);

        Assert.Equal("user-123-sub", KeycloakClaimsExtractor.ExtractUserId(principal));
        Assert.Equal("jti-abc-456", KeycloakClaimsExtractor.ExtractJwtId(principal));
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(exp), KeycloakClaimsExtractor.ExtractExpirationUtc(principal));

        var roles = KeycloakClaimsExtractor.ExtractRoles(principal, "ticketflow-api");
        string[] expectedRoles = ["client", "controller", "organizer"];
        Assert.Equal(expectedRoles, roles);
    }

    [Fact]
    public void ExtractRoles_MalformedRealmAccessJson_FailsClosedWithEmptyRoles()
    {
        var identity = new ClaimsIdentity(
            [
                new Claim(IdentityConstants.SubjectClaim, "user-123"),
                new Claim(IdentityConstants.RealmAccessClaim, "{invalid-json")
            ],
            authenticationType: "Bearer");

        var roles = KeycloakClaimsExtractor.ExtractRoles(new ClaimsPrincipal(identity));
        Assert.Empty(roles);
    }

    [Fact]
    public void KeycloakOptions_EnforcesHttpsAndPkceS256ByDefault()
    {
        var insecure = new KeycloakOptions
        {
            Authority = "http://idp.ticketflow.example/realms/ticketflow"
        };
        Assert.Throws<InvalidOperationException>(() => insecure.ValidateSecurityDefaults());

        var weakPkce = new KeycloakOptions
        {
            Authority = "https://idp.ticketflow.example/realms/ticketflow",
            PkceMethod = "plain"
        };
        Assert.Throws<InvalidOperationException>(() => weakPkce.ValidateSecurityDefaults());

        var localDev = new KeycloakOptions
        {
            Authority = "http://localhost:8080/realms/ticketflow",
            RequireHttpsMetadata = false
        };
        localDev.ValidateSecurityDefaults();
        Assert.Equal("http://localhost:8080/realms/ticketflow", localDev.GetEffectiveIssuer());
    }

    [Fact]
    public void SanitizedKeycloakRealm_ContainsPkceAudienceMapperRotationAndControllerRole()
    {
        var repoRoot = FindRepoRoot();
        var realmPath = Path.Combine(repoRoot, "keycloak", "ticketflow-realm.sanitized.json");
        Assert.True(File.Exists(realmPath));

        using var doc = JsonDocument.Parse(File.ReadAllText(realmPath));
        var root = doc.RootElement;

        Assert.True(root.GetProperty("revokeRefreshToken").GetBoolean());
        Assert.Equal(0, root.GetProperty("refreshTokenMaxReuse").GetInt32());
        Assert.True(!root.TryGetProperty("users", out var users) || users.GetArrayLength() == 0);

        var roleNames = root.GetProperty("roles").GetProperty("realm")
            .EnumerateArray()
            .Select(r => r.GetProperty("name").GetString())
            .ToArray();
        Assert.Contains("customer", roleNames);
        Assert.Contains("organizer", roleNames);
        Assert.Contains("admin", roleNames);
        Assert.Contains("controller", roleNames);

        var webClient = root.GetProperty("clients")
            .EnumerateArray()
            .Single(c => c.GetProperty("clientId").GetString() == "ticketflow-web");

        Assert.True(webClient.GetProperty("publicClient").GetBoolean());
        Assert.Equal("S256", webClient.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString());

        var mappers = webClient.GetProperty("protocolMappers")
            .EnumerateArray()
            .Select(m => m.GetProperty("name").GetString())
            .ToArray();
        Assert.Contains("ticketflow-api-audience", mappers);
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
