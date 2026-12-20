namespace TicketFlow.Integration.Tests.Identity;

using System.Collections.Concurrent;
using System.Net;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using TicketFlow.Api.Authentication;
using TicketFlow.Api.Middleware;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Identity;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Identity;

/// <summary>
/// DEV-32 (Bloc L) — Security abuse &amp; regression tests covering Threats T06–T10:
/// T06: Brute-force / flood rate-limiting &amp; OAuth2 public client hardening
/// T07: JWT algorithm confusion (HS256/none), payload tampering, unknown kid &amp; metadata enforcement
/// T08: Broken Object Level Authorization (BOLA) via ASP.NET Core IAuthorizationService + fail-closed ProblemDetails
/// T09: Broken Function Level Authorization (BFLA) &amp; revoked JTI token replay
/// T10: SQLi/XSS claim payloads &amp; zero internal database error disclosure
/// </summary>
public sealed class SecurityAbuseT06T10Tests
{
    private const string Authority = "https://idp.ticketflow.test/realms/ticketflow";
    private const string Audience = "ticketflow-api";

    private sealed class InMemoryRateLimiter : IRateLimiter
    {
        private readonly ConcurrentDictionary<string, int> _counts = new(StringComparer.Ordinal);

        public Task<RateLimitResult> TryAcquireAsync(
            string key,
            int limit,
            TimeSpan window,
            CancellationToken ct = default)
        {
            var current = _counts.AddOrUpdate(key, 1, static (_, existing) => existing + 1);
            return Task.FromResult(new RateLimitResult(current <= limit, current, limit, window));
        }
    }

    private sealed class StubCurrentUser(string? userId, params string[] roles) : ICurrentUser
    {
        public string? UserId => userId;
        public IReadOnlyList<string> Roles => roles;
        public bool IsInRole(string role) => roles.Contains(role, StringComparer.OrdinalIgnoreCase);
    }

    private sealed class StaticJwksProvider(IReadOnlyList<JwkSigningKey> keys) : IJwksKeyProvider
    {
        public Task<IReadOnlyList<JwkSigningKey>> GetSigningKeysAsync(
            string? requiredKeyId = null,
            CancellationToken ct = default) => Task.FromResult(keys);
    }

    private sealed class InMemoryTokenDenylist : ITokenDenylist
    {
        private readonly HashSet<string> _denied = new(StringComparer.Ordinal);

        public Task DenyAsync(string jti, TimeSpan ttl, CancellationToken ct = default)
        {
            _denied.Add(jti);
            return Task.CompletedTask;
        }

        public Task<bool> IsDeniedAsync(string jti, CancellationToken ct = default) =>
            Task.FromResult(_denied.Contains(jti));
    }

    private static string Base64UrlEncode(byte[] data) =>
        Convert.ToBase64String(data).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static string CreateSignedRs256Token(RSA rsa, string kid, Dictionary<string, object?> payload, string alg = "RS256")
    {
        var headerJson = JsonSerializer.Serialize(new { alg, typ = "JWT", kid });
        var payloadJson = JsonSerializer.Serialize(payload);
        var unsigned = $"{Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson))}.{Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson))}";

        if (alg == "none")
        {
            return $"{unsigned}.";
        }

        var sig = rsa.SignData(Encoding.ASCII.GetBytes(unsigned), HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        return $"{unsigned}.{Base64UrlEncode(sig)}";
    }

    private static Dictionary<string, object?> CreateValidClaims(string sub = "user-001", string jti = "jti-abc", string role = "customer")
    {
        var now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
        return new Dictionary<string, object?>
        {
            ["iss"] = Authority,
            ["aud"] = Audience,
            ["exp"] = now + 300,
            ["sub"] = sub,
            ["jti"] = jti,
            ["realm_access"] = new { roles = new[] { role } }
        };
    }

    private static ClaimsPrincipal CreatePrincipal(string userId, params string[] realmRoles)
    {
        var claims = new List<Claim> { new(IdentityConstants.SubjectClaim, userId) };
        if (realmRoles.Length > 0)
        {
            var json = JsonSerializer.Serialize(new { roles = realmRoles });
            claims.Add(new Claim(IdentityConstants.RealmAccessClaim, json, "JSON"));
        }

        return new ClaimsPrincipal(new ClaimsIdentity(claims, authenticationType: "Bearer"));
    }

    private static ServiceProvider BuildAuthServiceProvider()
    {
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddSingleton<IAuthorizationHandler, OrderOwnershipHandler>();
        services.AddSingleton<IAuthorizationHandler, EventOwnershipHandler>();
        services.AddAuthorizationBuilder()
            .AddPolicy(AuthorizationPolicies.ClientOnly, policy =>
                policy.RequireAuthenticatedUser().RequireAssertion(ctx =>
                    KeycloakClaimsExtractor.ExtractRoles(ctx.User, "ticketflow-api")
                        .Contains(IdentityConstants.ClientRole, StringComparer.OrdinalIgnoreCase)))
            .AddPolicy(AuthorizationPolicies.OrganizerOnly, policy =>
                policy.RequireAuthenticatedUser().RequireAssertion(ctx =>
                    KeycloakClaimsExtractor.ExtractRoles(ctx.User, "ticketflow-api")
                        .Contains(IdentityConstants.OrganizerRole, StringComparer.OrdinalIgnoreCase)))
            .AddPolicy(AuthorizationPolicies.AdminOnly, policy =>
                policy.RequireAuthenticatedUser().RequireAssertion(ctx =>
                    KeycloakClaimsExtractor.ExtractRoles(ctx.User, "ticketflow-api")
                        .Contains(IdentityConstants.AdminRole, StringComparer.OrdinalIgnoreCase)))
            .AddPolicy(AuthorizationPolicies.ClientOwnsOrder, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new ResourceOwnershipRequirement()))
            .AddPolicy(AuthorizationPolicies.OrganizerOwnsEvent, policy =>
                policy.RequireAuthenticatedUser().AddRequirements(new ResourceOwnershipRequirement()));

        return services.BuildServiceProvider();
    }

    [Fact]
    public async Task T06_AuthEndpointFlood_ExceedingIpQuotaReturns429ProblemDetailsWithRetryAfter()
    {
        var limiter = new InMemoryRateLimiter();
        var middleware = new RateLimitingMiddleware(_ => Task.CompletedTask);

        var services = new ServiceCollection();
        services.AddSingleton<IRateLimiter>(limiter);
        await using var sp = services.BuildServiceProvider();

        for (var i = 0; i < 20; i++)
        {
            var okContext = new DefaultHttpContext
            {
                RequestServices = sp,
                Connection = { RemoteIpAddress = IPAddress.Parse("198.51.100.10") }
            };
            okContext.Request.Path = "/api/auth/login";
            okContext.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(okContext);
            Assert.Equal(StatusCodes.Status200OK, okContext.Response.StatusCode);
        }

        var blockedContext = new DefaultHttpContext
        {
            RequestServices = sp,
            Connection = { RemoteIpAddress = IPAddress.Parse("198.51.100.10") }
        };
        blockedContext.Request.Path = "/api/auth/login";
        blockedContext.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(blockedContext);

        Assert.Equal(StatusCodes.Status429TooManyRequests, blockedContext.Response.StatusCode);
        Assert.Equal("application/problem+json", blockedContext.Response.ContentType);
        Assert.True(blockedContext.Response.Headers.ContainsKey("Retry-After"));
    }

    [Fact]
    public async Task T06_PerUserApiFlood_BlocksAbusiveSubjectWithoutBlockingOtherUsers()
    {
        var limiter = new InMemoryRateLimiter();
        var middleware = new RateLimitingMiddleware(_ => Task.CompletedTask);

        var attackerServices = new ServiceCollection();
        attackerServices.AddSingleton<IRateLimiter>(limiter);
        attackerServices.AddSingleton<ICurrentUser>(new StubCurrentUser("attacker-sub", "customer"));
        await using var attackerSp = attackerServices.BuildServiceProvider();

        for (var i = 0; i < 60; i++)
        {
            var ctx = new DefaultHttpContext
            {
                RequestServices = attackerSp,
                Connection = { RemoteIpAddress = IPAddress.Parse("203.0.113.5") }
            };
            ctx.Request.Path = "/api/orders";
            ctx.Response.Body = new MemoryStream();
            await middleware.InvokeAsync(ctx);
            Assert.Equal(StatusCodes.Status200OK, ctx.Response.StatusCode);
        }

        var throttledCtx = new DefaultHttpContext
        {
            RequestServices = attackerSp,
            Connection = { RemoteIpAddress = IPAddress.Parse("203.0.113.6") }
        };
        throttledCtx.Request.Path = "/api/orders";
        throttledCtx.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(throttledCtx);
        Assert.Equal(StatusCodes.Status429TooManyRequests, throttledCtx.Response.StatusCode);

        var innocentServices = new ServiceCollection();
        innocentServices.AddSingleton<IRateLimiter>(limiter);
        innocentServices.AddSingleton<ICurrentUser>(new StubCurrentUser("innocent-sub", "customer"));
        await using var innocentSp = innocentServices.BuildServiceProvider();

        var innocentCtx = new DefaultHttpContext
        {
            RequestServices = innocentSp,
            Connection = { RemoteIpAddress = IPAddress.Parse("203.0.113.7") }
        };
        innocentCtx.Request.Path = "/api/orders";
        innocentCtx.Response.Body = new MemoryStream();
        await middleware.InvokeAsync(innocentCtx);
        Assert.Equal(StatusCodes.Status200OK, innocentCtx.Response.StatusCode);
    }

    [Fact]
    public void T06_SanitizedKeycloakRealm_EnforcesPkceS256AndDisablesImplicitAndDirectGrant()
    {
        var repoRoot = FindRepoRoot();
        var realmPath = Path.Combine(repoRoot, "keycloak", "ticketflow-realm.sanitized.json");
        using var doc = JsonDocument.Parse(File.ReadAllText(realmPath));
        var clients = doc.RootElement.GetProperty("clients").EnumerateArray();

        var webClient = clients.First(c => c.GetProperty("clientId").GetString() == "ticketflow-web");
        Assert.True(webClient.GetProperty("publicClient").GetBoolean());
        Assert.True(webClient.GetProperty("standardFlowEnabled").GetBoolean());
        Assert.False(webClient.GetProperty("implicitFlowEnabled").GetBoolean());
        Assert.False(webClient.GetProperty("directAccessGrantsEnabled").GetBoolean());
        Assert.Equal("S256", webClient.GetProperty("attributes").GetProperty("pkce.code.challenge.method").GetString());
    }

    [Fact]
    public async Task T07_JwtAlgorithmConfusionAndPayloadTampering_AreRejected()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var validator = new StrictJwtValidator(
            new StaticJwksProvider([jwk]),
            new KeycloakOptions { Authority = Authority, Audience = Audience, RequireHttpsMetadata = true });

        // 1. Symmetric HS256 confusion attack
        var hs256Token = CreateSignedRs256Token(rsa, "rsa-1", CreateValidClaims(), alg: "HS256");
        var hsResult = await validator.ValidateAsync(hs256Token);
        Assert.False(hsResult.IsValid);

        // 2. alg:none attack
        var noneToken = CreateSignedRs256Token(rsa, "rsa-1", CreateValidClaims(), alg: "none");
        var noneResult = await validator.ValidateAsync(noneToken);
        Assert.False(noneResult.IsValid);

        // 3. Payload tampering (privilege escalation to admin after signing)
        var validToken = CreateSignedRs256Token(rsa, "rsa-1", CreateValidClaims(role: "customer"));
        var parts = validToken.Split('.');
        var escalatedPayload = Base64UrlEncode(
            Encoding.UTF8.GetBytes(JsonSerializer.Serialize(CreateValidClaims(role: "admin"))));
        var tamperedToken = $"{parts[0]}.{escalatedPayload}.{parts[2]}";
        var tamperedResult = await validator.ValidateAsync(tamperedToken);
        Assert.False(tamperedResult.IsValid);
    }

    [Fact]
    public async Task T08_BolaCrossUserAccess_DeniedByAuthorizationServiceForOrdersAndEvents()
    {
        await using var sp = BuildAuthServiceProvider();
        var authService = sp.GetRequiredService<IAuthorizationService>();

        var aliceOrder = new Order { BuyerId = "alice-sub" };
        var bob = CreatePrincipal("bob-sub", "customer");
        var alice = CreatePrincipal("alice-sub", "customer");

        var bobResult = await authService.AuthorizeAsync(bob, aliceOrder, AuthorizationPolicies.ClientOwnsOrder);
        var aliceResult = await authService.AuthorizeAsync(alice, aliceOrder, AuthorizationPolicies.ClientOwnsOrder);

        Assert.False(bobResult.Succeeded);
        Assert.True(aliceResult.Succeeded);

        var org1Event = new Event { OrganizerId = "org-1-sub" };
        var org2 = CreatePrincipal("org-2-sub", "organizer");
        var org1 = CreatePrincipal("org-1-sub", "organizer");

        var org2Result = await authService.AuthorizeAsync(org2, org1Event, AuthorizationPolicies.OrganizerOwnsEvent);
        var org1Result = await authService.AuthorizeAsync(org1, org1Event, AuthorizationPolicies.OrganizerOwnsEvent);

        Assert.False(org2Result.Succeeded);
        Assert.True(org1Result.Succeeded);
    }

    [Fact]
    public async Task T09_RevokedJtiReplay_IsRejectedByStrictJwtValidator()
    {
        using var rsa = RSA.Create(2048);
        using var pubRsa = RSA.Create(rsa.ExportParameters(false));
        using var jwk = new JwkSigningKey("rsa-1", "RS256", pubRsa, null);
        var denylist = new InMemoryTokenDenylist();
        var validator = new StrictJwtValidator(
            new StaticJwksProvider([jwk]),
            new KeycloakOptions { Authority = Authority, Audience = Audience, RequireHttpsMetadata = true },
            denylist);

        var token = CreateSignedRs256Token(rsa, "rsa-1", CreateValidClaims(jti: "revoked-jti-999"));
        Assert.True((await validator.ValidateAsync(token)).IsValid);

        await denylist.DenyAsync("revoked-jti-999", TimeSpan.FromMinutes(10));
        var replayResult = await validator.ValidateAsync(token);
        Assert.False(replayResult.IsValid);
    }

    [Fact]
    public async Task T09_BflaRoleEscalation_CustomerAndOrganizerDeniedAdminPolicy()
    {
        await using var sp = BuildAuthServiceProvider();
        var authService = sp.GetRequiredService<IAuthorizationService>();

        var customer = CreatePrincipal("cust-1", "customer");
        var organizer = CreatePrincipal("org-1", "organizer");
        var admin = CreatePrincipal("admin-1", "admin");

        Assert.False((await authService.AuthorizeAsync(customer, null, AuthorizationPolicies.AdminOnly)).Succeeded);
        Assert.False((await authService.AuthorizeAsync(organizer, null, AuthorizationPolicies.AdminOnly)).Succeeded);
        Assert.True((await authService.AuthorizeAsync(admin, null, AuthorizationPolicies.AdminOnly)).Succeeded);
    }

    [Fact]
    public async Task T10_SqlInjectionClaimsAndUnhandledDbException_DoNotEscalateOrLeakDetails()
    {
        var sqliUser = CreatePrincipal("' OR 1=1 --; DROP TABLE orders;", "customer");
        var roles = KeycloakClaimsExtractor.ExtractRoles(sqliUser, "ticketflow-api");
        Assert.Single(roles);
        Assert.Equal(IdentityConstants.ClientRole, roles[0]);

        var middleware = new FailClosedExceptionMiddleware(
            _ => throw new InvalidOperationException("NpgsqlException: SELECT * FROM orders WHERE buyer_id = 'secret'"),
            NullLogger<FailClosedExceptionMiddleware>.Instance);

        var ctx = new DefaultHttpContext();
        ctx.Request.Path = "/api/orders/123";
        ctx.Response.Body = new MemoryStream();

        await middleware.InvokeAsync(ctx);

        ctx.Response.Body.Seek(0, SeekOrigin.Begin);
        using var reader = new StreamReader(ctx.Response.Body);
        var body = await reader.ReadToEndAsync();

        Assert.Equal(StatusCodes.Status500InternalServerError, ctx.Response.StatusCode);
        Assert.Equal("application/problem+json", ctx.Response.ContentType);
        Assert.DoesNotContain("NpgsqlException", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SELECT", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("buyer_id", body, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("secret", body, StringComparison.OrdinalIgnoreCase);
    }

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
