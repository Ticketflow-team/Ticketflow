namespace TicketFlow.Infrastructure.Cache;

using StackExchange.Redis;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Denylist de <c>jti</c> sur Valkey. Convention de cle : <c>jti:deny:{jti}</c>.
/// Le TTL doit valoir la duree de vie restante du jeton → nettoyage automatique.
/// </summary>
public sealed class RedisTokenDenylist : ITokenDenylist
{
    private const string Prefix = "jti:deny:";
    private readonly IConnectionMultiplexer _multiplexer;

    public RedisTokenDenylist(IConnectionMultiplexer multiplexer)
    {
        ArgumentNullException.ThrowIfNull(multiplexer);
        _multiplexer = multiplexer;
    }

    public async Task DenyAsync(string jti, TimeSpan ttl, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jti);
        ct.ThrowIfCancellationRequested();
        var db = _multiplexer.GetDatabase();
        await db.StringSetAsync(Prefix + jti, "1", expiry: ttl).ConfigureAwait(false);
    }

    public async Task<bool> IsDeniedAsync(string jti, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(jti);
        ct.ThrowIfCancellationRequested();
        var db = _multiplexer.GetDatabase();
        return await db.KeyExistsAsync(Prefix + jti).ConfigureAwait(false);
    }
}
