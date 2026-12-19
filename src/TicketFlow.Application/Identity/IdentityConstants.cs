namespace TicketFlow.Application.Identity;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;

/// <summary>
/// Canonical TicketFlow identity constants shared across API, Application, and Infrastructure (DEV-07).
/// </summary>
public static class IdentityConstants
{
    public const string ClientRole = "client";
    public const string OrganizerRole = "organizer";
    public const string ControllerRole = "controller";
    public const string AdminRole = "admin";

    /// <summary>
    /// Legacy Keycloak realm role alias preserved for backward compatibility with Part 1 (X6).
    /// </summary>
    public const string LegacyCustomerRole = "customer";

    public const string SubjectClaim = "sub";
    public const string JwtIdClaim = "jti";
    public const string ExpirationClaim = "exp";
    public const string RealmAccessClaim = "realm_access";
    public const string ResourceAccessClaim = "resource_access";
    public const string RolesClaim = "roles";
    public const string RoleClaim = "role";

    private static readonly HashSet<string> AllowedRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        ClientRole,
        OrganizerRole,
        ControllerRole,
        AdminRole
    };

    /// <summary>
    /// Normalizes a raw role name to its canonical TicketFlow role if it belongs to the approved allowlist.
    /// Returns <c>null</c> for unrecognized or internal Keycloak roles.
    /// </summary>
    public static string? NormalizeRole(string? rawRole)
    {
        if (string.IsNullOrWhiteSpace(rawRole))
        {
            return null;
        }

        var trimmed = rawRole.Trim();

        if (trimmed.Equals(LegacyCustomerRole, StringComparison.OrdinalIgnoreCase))
        {
            return ClientRole;
        }

        if (!AllowedRoles.Contains(trimmed))
        {
            return null;
        }

        if (trimmed.Equals(ClientRole, StringComparison.OrdinalIgnoreCase))
        {
            return ClientRole;
        }

        if (trimmed.Equals(OrganizerRole, StringComparison.OrdinalIgnoreCase))
        {
            return OrganizerRole;
        }

        if (trimmed.Equals(ControllerRole, StringComparison.OrdinalIgnoreCase))
        {
            return ControllerRole;
        }

        return AdminRole;
    }

    /// <summary>
    /// Builds an explicit public <see cref="ProfileDto"/> from the server-verified <see cref="ICurrentUser"/>.
    /// </summary>
    public static ProfileDto ToProfileDto(ICurrentUser currentUser)
    {
        ArgumentNullException.ThrowIfNull(currentUser);

        var userId = currentUser.UserId ?? string.Empty;
        return new ProfileDto(userId, currentUser.Roles);
    }
}
