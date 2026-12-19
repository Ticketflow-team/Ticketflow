namespace TicketFlow.Api.Modules;

using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using TicketFlow.Api.Authentication;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Identity;
using TicketFlow.Infrastructure.Identity;

/// <summary>
/// Server-side <see cref="ICurrentUser"/> backed by the current HTTP request's verified JWT principal (DEV-07).
/// </summary>
public sealed class HttpContextCurrentUser : ICurrentUser
{
    private readonly IHttpContextAccessor _httpContextAccessor;
    private readonly KeycloakOptions _options;

    public HttpContextCurrentUser(IHttpContextAccessor httpContextAccessor, KeycloakOptions options)
    {
        ArgumentNullException.ThrowIfNull(httpContextAccessor);
        ArgumentNullException.ThrowIfNull(options);
        _httpContextAccessor = httpContextAccessor;
        _options = options;
    }

    public string? UserId => KeycloakClaimsExtractor.ExtractUserId(_httpContextAccessor.HttpContext?.User);

    public IReadOnlyList<string> Roles =>
        KeycloakClaimsExtractor.ExtractRoles(_httpContextAccessor.HttpContext?.User, _options.ApiClientId);

    public bool IsInRole(string role)
    {
        var canonical = IdentityConstants.NormalizeRole(role);
        if (canonical is null)
        {
            return false;
        }

        return Roles.Contains(canonical, StringComparer.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Identity vertical-slice DI registration and Minimal API endpoints (DEV-07 / UC1).
/// Follows the modular pattern in Architecture-Application-TicketFlow.md §4.3.
/// </summary>
public static class IdentityModule
{
    private static readonly TimeSpan DefaultRevocationTtl = TimeSpan.FromMinutes(5);

    public static IServiceCollection AddIdentityModule(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        services.AddKeycloakOptions(configuration);
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentUser, HttpContextCurrentUser>();
        services.AddSingleton<IMfaAssuranceEvaluator, MfaAssuranceEvaluator>();
        services.AddHttpClient<IHibpPasswordChecker, HibpPwnedPasswordChecker>(static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(5);
        });

        services.AddHttpClient("keycloak-jwks", static client =>
        {
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        services.AddSingleton<IJwksKeyProvider>(static sp =>
        {
            var factory = sp.GetRequiredService<IHttpClientFactory>();
            var options = sp.GetRequiredService<KeycloakOptions>();
            return new KeycloakJwksKeyProvider(factory.CreateClient("keycloak-jwks"), options);
        });
        services.AddScoped<IJwtTokenValidator>(static sp =>
            new StrictJwtValidator(
                sp.GetRequiredService<IJwksKeyProvider>(),
                sp.GetRequiredService<KeycloakOptions>(),
                sp.GetService<ITokenDenylist>()));

        services
            .AddAuthentication(StrictJwtAuthenticationHandler.SchemeName)
            .AddScheme<AuthenticationSchemeOptions, StrictJwtAuthenticationHandler>(
                StrictJwtAuthenticationHandler.SchemeName,
                static _ => { });

        var apiClientId = configuration[$"{KeycloakOptions.SectionName}:{nameof(KeycloakOptions.ApiClientId)}"]
                          ?? "ticketflow-api";

        services.AddSingleton<IAuthorizationHandler, OrderOwnershipHandler>();
        services.AddSingleton<IAuthorizationHandler, EventOwnershipHandler>();

        services.AddAuthorization(options =>
        {
            // DEV-11 / T05 / T09 : Deny-by-default — every endpoint requires authentication unless AllowAnonymous.
            options.FallbackPolicy = new AuthorizationPolicyBuilder()
                .RequireAuthenticatedUser()
                .Build();

            options.AddPolicy(AuthorizationPolicies.ClientOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireAssertion(ctx => HasNormalizedRole(ctx, IdentityConstants.ClientRole, apiClientId)));

            options.AddPolicy(AuthorizationPolicies.OrganizerOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireAssertion(ctx => HasNormalizedRole(ctx, IdentityConstants.OrganizerRole, apiClientId)));

            options.AddPolicy(AuthorizationPolicies.ControllerOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireAssertion(ctx => HasNormalizedRole(ctx, IdentityConstants.ControllerRole, apiClientId)));

            options.AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
                policy.RequireAuthenticatedUser()
                      .RequireAssertion(ctx => HasNormalizedRole(ctx, IdentityConstants.AdminRole, apiClientId)));

            options.AddPolicy(AuthorizationPolicies.ClientOwnsOrder, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ResourceOwnershipRequirement()));

            options.AddPolicy(AuthorizationPolicies.OrganizerOwnsEvent, policy =>
                policy.RequireAuthenticatedUser()
                      .AddRequirements(new ResourceOwnershipRequirement()));
        });

        return services;
    }

    public static IEndpointRouteBuilder MapIdentityModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var authGroup = app.MapGroup("/api/auth").WithTags("Identity");

        // Public non-secret OIDC + PKCE bootstrap metadata for the SPA (ticketflow-web).
        authGroup.MapGet("/config", (KeycloakOptions options) =>
        {
            return Results.Ok(new
            {
                authority = options.Authority,
                clientId = options.PublicClientId,
                audience = options.Audience,
                pkceMethod = options.PkceMethod,
                configured = options.IsConfigured
            });
        }).AllowAnonymous()
        .WithName("GetOidcConfig");

        // Revokes the caller's token jti in Valkey denylist (T09) when authenticated.
        authGroup.MapPost("/logout", async (
            HttpContext httpContext,
            CancellationToken ct) =>
        {
            var userId = KeycloakClaimsExtractor.ExtractUserId(httpContext.User);
            if (userId is null)
            {
                return UnauthorizedProblem(httpContext.Request.Path);
            }

            var tokenDenylist = httpContext.RequestServices.GetService<ITokenDenylist>();
            if (tokenDenylist is not null)
            {
                var clock = httpContext.RequestServices.GetService<IClock>();
                var jti = KeycloakClaimsExtractor.ExtractJwtId(httpContext.User);
                if (!string.IsNullOrWhiteSpace(jti))
                {
                    var now = clock?.UtcNow ?? DateTimeOffset.UtcNow;
                    var exp = KeycloakClaimsExtractor.ExtractExpirationUtc(httpContext.User);
                    var remaining = exp.HasValue && exp.Value > now
                        ? exp.Value - now
                        : DefaultRevocationTtl;

                    await tokenDenylist.DenyAsync(jti, remaining, ct);
                }
            }

            return Results.NoContent();
        }).RequireAuthorization()
        .WithName("Logout");

        // Current authenticated user profile (ProfileDto from DEV-01 §7).
        app.MapGet("/api/me", (HttpContext httpContext, ICurrentUser currentUser) =>
        {
            if (string.IsNullOrWhiteSpace(currentUser.UserId))
            {
                return UnauthorizedProblem(httpContext.Request.Path);
            }

            return Results.Ok(IdentityConstants.ToProfileDto(currentUser));
        })
        .RequireAuthorization()
        .WithTags("Identity")
        .WithName("GetCurrentProfile");

        return app;
    }

    private static bool HasNormalizedRole(
        AuthorizationHandlerContext context,
        string requiredRole,
        string apiClientId)
    {
        var roles = KeycloakClaimsExtractor.ExtractRoles(context.User, apiClientId);
        return roles.Contains(requiredRole, StringComparer.OrdinalIgnoreCase);
    }

    private static IResult UnauthorizedProblem(PathString path)
    {
        return Results.Problem(
            statusCode: StatusCodes.Status401Unauthorized,
            title: "Authentication required.",
            detail: "A valid authenticated identity is required to access this resource.",
            type: "https://tools.ietf.org/html/rfc9457",
            instance: path);
    }
}
