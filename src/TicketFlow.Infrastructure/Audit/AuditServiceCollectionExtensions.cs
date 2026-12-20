namespace TicketFlow.Infrastructure.Audit;

using Microsoft.Extensions.DependencyInjection;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Enregistrement DI du journal d'audit chaîné (DEV-22). Une seule instance (scoped, car elle s'appuie sur
/// le <see cref="IAppDbContext"/> scoped) sert les deux ports : écriture (<see cref="IAuditLog"/>) et
/// vérification (<see cref="IAuditChainVerifier"/>).
/// </summary>
public static class AuditServiceCollectionExtensions
{
    public static IServiceCollection AddAuditInfrastructure(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<HashChainedAuditLog>();
        services.AddScoped<IAuditLog>(sp => sp.GetRequiredService<HashChainedAuditLog>());
        services.AddScoped<IAuditChainVerifier>(sp => sp.GetRequiredService<HashChainedAuditLog>());

        return services;
    }
}
