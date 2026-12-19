namespace TicketFlow.Infrastructure.Identity;

using System.Security.Claims;
using System.Text.Json;
using TicketFlow.Application.Identity;

/// <summary>
/// Extracts and normalizes server-verified identity claims from Keycloak JWT principals (DEV-07 / T05 / T09).
/// Pure BCL implementation (no ASP.NET Core package dependency required in Infrastructure).
/// </summary>
public static class KeycloakClaimsExtractor
{
    /// <summary>
    /// Extracts the canonical subject (<c>sub</c>) identifier for the authenticated user.
    /// </summary>
    public static string? ExtractUserId(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var sub = principal.FindFirst(IdentityConstants.SubjectClaim)?.Value;
        if (!string.IsNullOrWhiteSpace(sub))
        {
            return sub.Trim();
        }

        var nameId = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
        return string.IsNullOrWhiteSpace(nameId) ? null : nameId.Trim();
    }

    /// <summary>
    /// Extracts the JWT ID (<c>jti</c>) claim for denylist revocation (T09).
    /// </summary>
    public static string? ExtractJwtId(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var jti = principal.FindFirst(IdentityConstants.JwtIdClaim)?.Value;
        return string.IsNullOrWhiteSpace(jti) ? null : jti.Trim();
    }

    /// <summary>
    /// Extracts the JWT expiration (<c>exp</c>) timestamp in UTC, if present and valid.
    /// </summary>
    public static DateTimeOffset? ExtractExpirationUtc(ClaimsPrincipal? principal)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return null;
        }

        var expValue = principal.FindFirst(IdentityConstants.ExpirationClaim)?.Value;
        if (long.TryParse(expValue, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out var unixSeconds) && unixSeconds > 0)
        {
            return DateTimeOffset.FromUnixTimeSeconds(unixSeconds);
        }

        return null;
    }

    /// <summary>
    /// Extracts, normalizes, and allowlist-filters TicketFlow roles from Keycloak claims
    /// (<c>realm_access.roles</c>, <c>resource_access.{clientId}.roles</c>, <c>roles</c>, <c>role</c>, <see cref="ClaimTypes.Role"/>).
    /// </summary>
    public static IReadOnlyList<string> ExtractRoles(ClaimsPrincipal? principal, string? apiClientId = null)
    {
        if (principal?.Identity?.IsAuthenticated != true)
        {
            return [];
        }

        var normalizedRoles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var claim in principal.Claims)
        {
            if (claim.Type == ClaimTypes.Role ||
                string.Equals(claim.Type, IdentityConstants.RoleClaim, StringComparison.OrdinalIgnoreCase) ||
                string.Equals(claim.Type, IdentityConstants.RolesClaim, StringComparison.OrdinalIgnoreCase))
            {
                AddNormalizedRole(normalizedRoles, claim.Value);
            }
            else if (string.Equals(claim.Type, IdentityConstants.RealmAccessClaim, StringComparison.OrdinalIgnoreCase))
            {
                ExtractRolesFromRealmAccess(normalizedRoles, claim.Value);
            }
            else if (!string.IsNullOrWhiteSpace(apiClientId) &&
                     string.Equals(claim.Type, IdentityConstants.ResourceAccessClaim, StringComparison.OrdinalIgnoreCase))
            {
                ExtractRolesFromResourceAccess(normalizedRoles, claim.Value, apiClientId);
            }
        }

        if (normalizedRoles.Count == 0)
        {
            return [];
        }

        return [.. normalizedRoles.OrderBy(static r => r, StringComparer.Ordinal)];
    }

    private static void AddNormalizedRole(HashSet<string> target, string? rawRole)
    {
        var canonical = IdentityConstants.NormalizeRole(rawRole);
        if (canonical is not null)
        {
            target.Add(canonical);
        }
    }

    private static void ExtractRolesFromRealmAccess(HashSet<string> target, string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (doc.RootElement.TryGetProperty("roles", out var rolesElement) &&
                rolesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in rolesElement.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        AddNormalizedRole(target, item.GetString());
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed claim JSON — fail-closed by granting no roles.
        }
    }

    private static void ExtractRolesFromResourceAccess(HashSet<string> target, string json, string apiClientId)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return;
        }

        try
        {
            using var doc = JsonDocument.Parse(json);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return;
            }

            if (doc.RootElement.TryGetProperty(apiClientId, out var clientElement) &&
                clientElement.ValueKind == JsonValueKind.Object &&
                clientElement.TryGetProperty("roles", out var rolesElement) &&
                rolesElement.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in rolesElement.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        AddNormalizedRole(target, item.GetString());
                    }
                }
            }
        }
        catch (JsonException)
        {
            // Ignore malformed claim JSON — fail-closed by granting no roles.
        }
    }
}
