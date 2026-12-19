namespace TicketFlow.Integration.Tests;

using TicketFlow.Infrastructure.Cache;

/// <summary>
/// Tests d'integration DEV-03 : les 3 primitives Valkey contre un vrai serveur.
/// Chaque cle est unique (GUID) → pas de collision entre executions.
/// </summary>
public sealed class ValkeyCacheIntegrationTests : IClassFixture<ValkeyFixture>
{
    private readonly ValkeyFixture _fixture;

    public ValkeyCacheIntegrationTests(ValkeyFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Idempotency_SecondTryBegin_IsRejected_AndStoredResponseRoundtrips()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        var store = new RedisIdempotencyStore(_fixture.Multiplexer!);
        var key = $"it-{Guid.NewGuid():N}";
        var ttl = TimeSpan.FromMinutes(1);

        var first = await store.TryBeginAsync(key, ttl);
        var second = await store.TryBeginAsync(key, ttl);

        Assert.True(first);                 // 1er appelant possede la cle
        Assert.False(second);               // rejeu bloque (anti T05)

        await store.SaveResponseAsync(key, "{\"status\":\"ok\"}", ttl);
        Assert.Equal("{\"status\":\"ok\"}", await store.GetStoredResponseAsync(key));
    }

    [SkippableFact]
    public async Task TokenDenylist_DeniedJti_IsReported()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        var denylist = new RedisTokenDenylist(_fixture.Multiplexer!);
        var jti = $"jti-{Guid.NewGuid():N}";

        Assert.False(await denylist.IsDeniedAsync(jti));
        await denylist.DenyAsync(jti, TimeSpan.FromMinutes(5));
        Assert.True(await denylist.IsDeniedAsync(jti));
    }

    [SkippableFact]
    public async Task RateLimiter_OverLimit_IsBlocked()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        var limiter = new RedisRateLimiter(_fixture.Multiplexer!);
        var key = $"rl-{Guid.NewGuid():N}";
        var window = TimeSpan.FromMinutes(1);

        var r1 = await limiter.TryAcquireAsync(key, permitLimit: 2, window);
        var r2 = await limiter.TryAcquireAsync(key, permitLimit: 2, window);
        var r3 = await limiter.TryAcquireAsync(key, permitLimit: 2, window);

        Assert.True(r1.Allowed);
        Assert.True(r2.Allowed);
        Assert.False(r3.Allowed);           // 3e requete > limite de 2
        Assert.Equal(3, r3.Count);
    }
}
