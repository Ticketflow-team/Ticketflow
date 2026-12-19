namespace TicketFlow.Integration.Tests.Identity;

using System.Security.Claims;
using TicketFlow.Application.Identity;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Identity;

public class AuthorizationPoliciesTests
{
    private static ClaimsPrincipal CreateUser(string userId, params string[] realmRoles)
    {
        var claims = new List<Claim>
        {
            new(IdentityConstants.SubjectClaim, userId)
        };

        if (realmRoles.Length > 0)
        {
            var json = System.Text.Json.JsonSerializer.Serialize(new { roles = realmRoles });
            claims.Add(new Claim(IdentityConstants.RealmAccessClaim, json, "JSON"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
    }

    [Theory]
    [InlineData("customer", AuthorizationPolicies.ClientOnly, true)]
    [InlineData("customer", AuthorizationPolicies.OrganizerOnly, false)]
    [InlineData("customer", AuthorizationPolicies.ControllerOnly, false)]
    [InlineData("customer", AuthorizationPolicies.AdminOnly, false)]
    [InlineData("organizer", AuthorizationPolicies.OrganizerOnly, true)]
    [InlineData("organizer", AuthorizationPolicies.AdminOnly, false)]
    [InlineData("controller", AuthorizationPolicies.ControllerOnly, true)]
    [InlineData("controller", AuthorizationPolicies.ClientOnly, false)]
    [InlineData("admin", AuthorizationPolicies.AdminOnly, true)]
    [InlineData("admin", AuthorizationPolicies.OrganizerOnly, false)]
    public void T05_T09_RoleMatrix_EnforcesLeastPrivilegeWithoutEscalation(
        string keycloakRole,
        string policyName,
        bool expectedAllowed)
    {
        var user = CreateUser("user-1", keycloakRole);
        var roles = KeycloakClaimsExtractor.ExtractRoles(user, "ticketflow-api");

        var requiredRole = policyName switch
        {
            AuthorizationPolicies.ClientOnly => IdentityConstants.ClientRole,
            AuthorizationPolicies.OrganizerOnly => IdentityConstants.OrganizerRole,
            AuthorizationPolicies.ControllerOnly => IdentityConstants.ControllerRole,
            AuthorizationPolicies.AdminOnly => IdentityConstants.AdminRole,
            _ => throw new ArgumentOutOfRangeException(nameof(policyName))
        };

        Assert.Equal(expectedAllowed, roles.Contains(requiredRole, StringComparer.OrdinalIgnoreCase));
    }

    [Fact]
    public void T04_T08_OrderOwnership_AllowsBuyerAndDeniesOtherUsers()
    {
        var order = new Order { BuyerId = "buyer-alice" };

        Assert.True(ResourceOwnershipEvaluator.IsOrderOwner(CreateUser("buyer-alice", "customer"), order));
        Assert.False(ResourceOwnershipEvaluator.IsOrderOwner(CreateUser("buyer-bob", "customer"), order));
        Assert.False(ResourceOwnershipEvaluator.IsOrderOwner(new ClaimsPrincipal(new ClaimsIdentity()), order));
    }

    [Fact]
    public void T04_EventOwnership_AllowsOrganizerAndDeniesOtherUsers()
    {
        var ev = new Event { OrganizerId = "org-1" };

        Assert.True(ResourceOwnershipEvaluator.IsEventOwner(CreateUser("org-1", "organizer"), ev));
        Assert.False(ResourceOwnershipEvaluator.IsEventOwner(CreateUser("org-2", "organizer"), ev));
        Assert.False(ResourceOwnershipEvaluator.IsEventOwner(new ClaimsPrincipal(new ClaimsIdentity()), ev));
    }
}
