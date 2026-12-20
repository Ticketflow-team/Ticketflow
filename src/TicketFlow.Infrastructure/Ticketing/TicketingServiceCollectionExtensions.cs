namespace TicketFlow.Infrastructure.Ticketing;

using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ticketing;

/// <summary>
/// DI registration for TicketFlow crypto-agile Ed25519 QR signing infrastructure (DEV-19 / DEV-20).
/// </summary>
public static class TicketingServiceCollectionExtensions
{
    public static IServiceCollection AddTicketingInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        var options = new TicketingOptions();
        var section = configuration.GetSection(TicketingOptions.SectionName);
        if (section.Exists())
        {
            options.SigningKeyId = section[nameof(TicketingOptions.SigningKeyId)] ?? options.SigningKeyId;
            options.SigningKeyBase64 = section[nameof(TicketingOptions.SigningKeyBase64)];
            if (int.TryParse(section[nameof(TicketingOptions.RotationWindowSeconds)], out var windowSec))
            {
                options.RotationWindowSeconds = windowSec;
            }

            foreach (var child in section.GetSection(nameof(TicketingOptions.PreviousPublicKeys)).GetChildren())
            {
                if (!string.IsNullOrWhiteSpace(child.Key) && !string.IsNullOrWhiteSpace(child.Value))
                {
                    options.PreviousPublicKeys[child.Key] = child.Value;
                }
            }
        }

        services.AddSingleton(options);
        services.AddSingleton<ITicketKeyStore>(sp =>
            new Ed25519TicketKeyStore(options, sp.GetService<ILogger<Ed25519TicketKeyStore>>()));
        services.AddSingleton<IRotatingTicketTokenService>(sp =>
            new Ed25519TicketSigner(sp.GetRequiredService<ITicketKeyStore>(), options));
        services.AddSingleton<ITicketSigner>(sp => sp.GetRequiredService<IRotatingTicketTokenService>());

        return services;
    }
}
