namespace TicketFlow.Infrastructure.Cache;

using Microsoft.Extensions.DependencyInjection;
using StackExchange.Redis;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Cablage DI du cache Valkey (idempotence, denylist jti, rate-limit) — DEV-03, owner C.
/// Le <see cref="IConnectionMultiplexer"/> est un singulier partage (thread-safe, multiplexe).
/// </summary>
public static class CacheServiceCollectionExtensions
{
    public static IServiceCollection AddCache(this IServiceCollection services, string connectionString)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);

        services.AddSingleton<IConnectionMultiplexer>(_ => ConnectionMultiplexer.Connect(connectionString));

        services.AddSingleton<IIdempotencyStore, RedisIdempotencyStore>();
        services.AddSingleton<ITokenDenylist, RedisTokenDenylist>();
        services.AddSingleton<IRateLimiter, RedisRateLimiter>();

        return services;
    }
}
