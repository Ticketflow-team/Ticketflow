namespace TicketFlow.Integration.Tests;

using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using TicketFlow.Api.Middleware;
using TicketFlow.Application.Abstractions;
using TicketFlow.Infrastructure.Cache;

/// <summary>
/// Tests DEV-15 du middleware d'idempotence : clé obligatoire (400), rejeu = même réponse (code
/// préservé), et isolation par utilisateur (durcissement anti-fuite inter-clients).
/// Les cas de rejeu utilisent le vrai store Valkey (skippés si injoignable).
/// </summary>
public sealed class IdempotencyMiddlewareTests : IClassFixture<ValkeyFixture>
{
    private readonly ValkeyFixture _valkey;

    public IdempotencyMiddlewareTests(ValkeyFixture valkey) => _valkey = valkey;

    [Fact]
    public async Task MissingKey_Returns400_AndDoesNotCallNext()
    {
        var called = false;
        var middleware = new IdempotencyKeyMiddleware(_ =>
        {
            called = true;
            return Task.CompletedTask;
        });

        var context = NewContext(EmptyProvider(), idempotencyKey: null, userId: "buyer-A");
        await middleware.InvokeAsync(context);

        Assert.Equal(StatusCodes.Status400BadRequest, context.Response.StatusCode);
        Assert.False(called); // écriture financière bloquée avant d'atteindre l'endpoint
    }

    [SkippableFact]
    public async Task Replay_ReturnsSameResponse_PreservesStatus_WithoutReexecuting()
    {
        Skip.IfNot(_valkey.Available, _valkey.SkipReason);
        var services = StoreProvider();
        var key = Guid.NewGuid().ToString("N");
        var calls = 0;

        var middleware = new IdempotencyKeyMiddleware(ctx =>
        {
            calls++;
            ctx.Response.StatusCode = StatusCodes.Status201Created;
            ctx.Response.ContentType = "application/json";
            return ctx.Response.WriteAsync($"{{\"id\":\"order-{calls}\"}}");
        });

        var first = NewContext(services, key, "buyer-A");
        await middleware.InvokeAsync(first);
        var firstBody = ReadBody(first);

        var second = NewContext(services, key, "buyer-A");
        await middleware.InvokeAsync(second);
        var secondBody = ReadBody(second);

        Assert.Equal(1, calls); // l'endpoint n'est exécuté qu'une seule fois
        Assert.Equal(StatusCodes.Status201Created, first.Response.StatusCode);
        Assert.Equal(StatusCodes.Status201Created, second.Response.StatusCode); // 201 préservé au rejeu
        Assert.Equal(firstBody, secondBody); // même réponse rejouée
        Assert.Equal("true", second.Response.Headers["Idempotent-Replayed"].ToString());
    }

    [SkippableFact]
    public async Task SameKey_DifferentUsers_AreIsolated()
    {
        Skip.IfNot(_valkey.Available, _valkey.SkipReason);
        var services = StoreProvider();
        var sharedKey = Guid.NewGuid().ToString("N");
        var calls = 0;

        var middleware = new IdempotencyKeyMiddleware(ctx =>
        {
            calls++;
            ctx.Response.StatusCode = StatusCodes.Status201Created;
            ctx.Response.ContentType = "application/json";
            return ctx.Response.WriteAsync($"{{\"id\":\"order-{calls}\"}}");
        });

        var userA = NewContext(services, sharedKey, "buyer-A");
        await middleware.InvokeAsync(userA);

        var userB = NewContext(services, sharedKey, "buyer-B"); // MÊME clé, autre utilisateur
        await middleware.InvokeAsync(userB);

        Assert.Equal(2, calls); // chaque utilisateur exécute son propre traitement
        Assert.NotEqual(ReadBody(userA), ReadBody(userB)); // B ne reçoit PAS la réponse de A
    }

    private static DefaultHttpContext NewContext(IServiceProvider services, string? idempotencyKey, string userId)
    {
        var context = new DefaultHttpContext { RequestServices = services };
        context.Request.Method = HttpMethods.Post;
        context.Request.Path = "/api/orders";
        if (idempotencyKey is not null)
        {
            context.Request.Headers["Idempotency-Key"] = idempotencyKey;
        }

        context.User = new ClaimsPrincipal(new ClaimsIdentity(
            [new Claim("sub", userId)], authenticationType: "test"));
        context.Response.Body = new MemoryStream();
        return context;
    }

    private static string ReadBody(HttpContext context)
    {
        context.Response.Body.Position = 0;
        using var reader = new StreamReader(context.Response.Body, Encoding.UTF8, leaveOpen: true);
        return reader.ReadToEnd();
    }

    private ServiceProvider StoreProvider()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IIdempotencyStore>(new RedisIdempotencyStore(_valkey.Multiplexer!));
        return services.BuildServiceProvider();
    }

    private static ServiceProvider EmptyProvider() => new ServiceCollection().BuildServiceProvider();
}
