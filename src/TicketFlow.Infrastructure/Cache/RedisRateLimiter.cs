namespace TicketFlow.Infrastructure.Cache;

using StackExchange.Redis;
using TicketFlow.Application.Abstractions;

/// <summary>
/// Limiteur de debit a fenetre fixe sur Valkey. Convention de cle : <c>rl:{key}</c>.
/// L'increment et la pose du TTL se font dans un script Lua <b>atomique</b> pour eviter la
/// course INCR/EXPIRE (une cle sans TTL bloquerait indefiniment).
/// </summary>
public sealed class RedisRateLimiter : IRateLimiter
{
    private const string Prefix = "rl:";

    // c = INCR(key) ; si premier hit de la fenetre, poser le TTL (PEXPIRE en millisecondes).
    private const string FixedWindowScript =
        "local c = redis.call('INCR', KEYS[1]) " +
        "if c == 1 then redis.call('PEXPIRE', KEYS[1], ARGV[1]) end " +
        "return c";

    private readonly IConnectionMultiplexer _multiplexer;

    public RedisRateLimiter(IConnectionMultiplexer multiplexer)
    {
        ArgumentNullException.ThrowIfNull(multiplexer);
        _multiplexer = multiplexer;
    }

    public async Task<RateLimitResult> TryAcquireAsync(string key, int permitLimit, TimeSpan window, CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(permitLimit);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(window.Ticks);
        ct.ThrowIfCancellationRequested();

        var db = _multiplexer.GetDatabase();
        var windowMs = (long)window.TotalMilliseconds;
        var result = await db.ScriptEvaluateAsync(
            FixedWindowScript,
            [Prefix + key],
            [windowMs]).ConfigureAwait(false);

        var count = (long)result;
        return new RateLimitResult(count <= permitLimit, count, permitLimit, window);
    }
}
