namespace TicketFlow.Infrastructure.Cache;

using StackExchange.Redis;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Store d'idempotence sur Valkey (anti-rejeu des ecritures financieres, T05).
/// Convention de cle : <c>idem:{Idempotency-Key}</c>.
/// </summary>
public sealed class RedisIdempotencyStore : IIdempotencyStore
{
    private const string Prefix = "idem:";
    private readonly IConnectionMultiplexer _multiplexer;

    public RedisIdempotencyStore(IConnectionMultiplexer multiplexer)
    {
        ArgumentNullException.ThrowIfNull(multiplexer);
        _multiplexer = multiplexer;
    }

    /// <summary>SETNX + TTL : vrai uniquement pour le premier appelant (il « possede » la cle).</summary>
    public async Task<bool> TryBeginAsync(string key, TimeSpan ttl, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ct.ThrowIfCancellationRequested();
        var db = _multiplexer.GetDatabase();
        return await db.StringSetAsync(Prefix + key, RedisValue.EmptyString, expiry: ttl, when: When.NotExists)
            .ConfigureAwait(false);
    }

    /// <summary>Renvoie la reponse enregistree, ou null si la requete est encore en cours (marqueur vide).</summary>
    public async Task<string?> GetStoredResponseAsync(string key, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ct.ThrowIfCancellationRequested();
        var db = _multiplexer.GetDatabase();
        var value = await db.StringGetAsync(Prefix + key).ConfigureAwait(false);
        return value.IsNullOrEmpty ? null : value.ToString();
    }

    /// <summary>Enregistre la reponse definitive (ecrase le marqueur) avec son TTL.</summary>
    public async Task SaveResponseAsync(string key, string json, TimeSpan ttl, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentNullException.ThrowIfNull(json);
        ct.ThrowIfCancellationRequested();
        var db = _multiplexer.GetDatabase();
        await db.StringSetAsync(Prefix + key, json, expiry: ttl).ConfigureAwait(false);
    }
}
