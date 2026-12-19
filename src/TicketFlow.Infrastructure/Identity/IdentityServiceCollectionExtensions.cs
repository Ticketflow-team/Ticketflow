namespace TicketFlow.Infrastructure.Identity;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

/// <summary>
/// Registers Keycloak configuration options in DI (DEV-07).
/// </summary>
public static class IdentityServiceCollectionExtensions
{
    public static IServiceCollection AddKeycloakOptions(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = new KeycloakOptions();
        var section = configuration.GetSection(KeycloakOptions.SectionName);
        if (section.Exists())
        {
            options.Authority = section[nameof(KeycloakOptions.Authority)] ?? options.Authority;
            options.Audience = section[nameof(KeycloakOptions.Audience)] ?? options.Audience;
            options.PublicClientId = section[nameof(KeycloakOptions.PublicClientId)] ?? options.PublicClientId;
            options.ApiClientId = section[nameof(KeycloakOptions.ApiClientId)] ?? options.ApiClientId;
            options.ExpectedIssuer = section[nameof(KeycloakOptions.ExpectedIssuer)];
            options.PkceMethod = section[nameof(KeycloakOptions.PkceMethod)] ?? options.PkceMethod;

            if (bool.TryParse(section[nameof(KeycloakOptions.RequireHttpsMetadata)], out var requireHttps))
            {
                options.RequireHttpsMetadata = requireHttps;
            }
        }

        options.ValidateSecurityDefaults();
        services.AddSingleton(options);

        return services;
    }
}
