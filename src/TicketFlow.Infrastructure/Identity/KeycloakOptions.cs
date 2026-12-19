namespace TicketFlow.Infrastructure.Identity;

/// <summary>
/// Configuration options for Keycloak OIDC/PKCE integration (DEV-07 / T01 / T18).
/// Contains no secrets; any confidential client secret must come from Key Vault or environment variables.
/// </summary>
public sealed class KeycloakOptions
{
    public const string SectionName = "Keycloak";

    /// <summary>
    /// Base issuer/authority URL of the Keycloak realm (e.g., https://idp.ticketflow.example/realms/ticketflow).
    /// </summary>
    public string Authority { get; set; } = string.Empty;

    /// <summary>
    /// Expected API audience claim (<c>aud</c>).
    /// </summary>
    public string Audience { get; set; } = "ticketflow-api";

    /// <summary>
    /// Public SPA client identifier used for Authorization Code + PKCE (S256).
    /// </summary>
    public string PublicClientId { get; set; } = "ticketflow-web";

    /// <summary>
    /// Confidential API client identifier.
    /// </summary>
    public string ApiClientId { get; set; } = "ticketflow-api";

    /// <summary>
    /// Enforces HTTPS for OIDC discovery/JWKS metadata (default <c>true</c>, fail-closed).
    /// May only be set to <c>false</c> for local loopback development.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = true;

    /// <summary>
    /// Optional explicit issuer override when the discovery host differs from the token <c>iss</c> claim.
    /// </summary>
    public string? ExpectedIssuer { get; set; }

    /// <summary>
    /// PKCE code challenge method enforced for public browser clients.
    /// </summary>
    public string PkceMethod { get; set; } = "S256";

    /// <summary>
    /// Validates that configured options satisfy security defaults.
    /// </summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(Authority);

    /// <summary>
    /// Returns the effective issuer used during token validation.
    /// </summary>
    public string GetEffectiveIssuer()
    {
        return string.IsNullOrWhiteSpace(ExpectedIssuer)
            ? Authority.TrimEnd('/')
            : ExpectedIssuer.TrimEnd('/');
    }

    /// <summary>
    /// Validates the authority URL scheme according to <see cref="RequireHttpsMetadata"/>.
    /// </summary>
    public void ValidateSecurityDefaults()
    {
        if (!IsConfigured)
        {
            return;
        }

        if (!Uri.TryCreate(Authority, UriKind.Absolute, out var authorityUri))
        {
            throw new InvalidOperationException("Keycloak:Authority must be a valid absolute URI.");
        }

        if (authorityUri.Scheme != Uri.UriSchemeHttps && authorityUri.Scheme != Uri.UriSchemeHttp)
        {
            throw new InvalidOperationException("Keycloak:Authority must use http or https scheme.");
        }

        if (RequireHttpsMetadata && authorityUri.Scheme != Uri.UriSchemeHttps)
        {
            throw new InvalidOperationException(
                "Keycloak:Authority must use HTTPS when RequireHttpsMetadata is enabled.");
        }

        if (!string.Equals(PkceMethod, "S256", StringComparison.Ordinal))
        {
            throw new InvalidOperationException("Keycloak:PkceMethod must be 'S256'.");
        }
    }
}
