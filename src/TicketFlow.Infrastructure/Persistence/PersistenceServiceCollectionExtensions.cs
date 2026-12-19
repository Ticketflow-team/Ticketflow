namespace TicketFlow.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Cablage DI de la couche de persistance (EF Core + PostgreSQL 16).
/// L'<see cref="AppDbContext"/> est expose a l'Application via le port <see cref="IAppDbContext"/>
/// (inversion de dependance) ; l'horloge via <see cref="IClock"/>.
/// Les requetes passent par EF Core : elles sont parametrees par defaut (anti-injection SQL).
/// </summary>
public static class PersistenceServiceCollectionExtensions
{
    public static IServiceCollection AddPersistence(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddDbContext<AppDbContext>(options => options.UseNpgsql(connectionString));

        // Le port de l'Application resout le meme AppDbContext (scoped).
        services.AddScoped<IAppDbContext>(sp => sp.GetRequiredService<AppDbContext>());

        // Horloge injectable (jamais DateTime.Now direct) → tests deterministes.
        services.AddSingleton<IClock, SystemClock>();

        return services;
    }
}
