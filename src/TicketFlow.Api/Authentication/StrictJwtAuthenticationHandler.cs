namespace TicketFlow.Api.Authentication;

using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using TicketFlow.Application.Identity;

/// <summary>
/// ASP.NET Core authentication handler delegating bearer validation to <see cref="IJwtTokenValidator"/>
/// and returning RFC 9457 ProblemDetails on 401/403 (DEV-08 / T05 / T09).
/// </summary>
public sealed class StrictJwtAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "StrictJwtBearer";
    private const string BearerPrefix = "Bearer ";

    private readonly IJwtTokenValidator _jwtValidator;

    public StrictJwtAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder,
        IJwtTokenValidator jwtValidator)
        : base(options, logger, encoder)
    {
        ArgumentNullException.ThrowIfNull(jwtValidator);
        _jwtValidator = jwtValidator;
    }

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue("Authorization", out var headerValues))
        {
            return AuthenticateResult.NoResult();
        }

        var header = headerValues.ToString();
        if (!header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase))
        {
            return AuthenticateResult.Fail("Authorization header must use Bearer scheme.");
        }

        var token = header[BearerPrefix.Length..].Trim();
        var result = await _jwtValidator.ValidateAsync(token, Context.RequestAborted);
        if (!result.IsValid || result.Principal is null)
        {
            return AuthenticateResult.Fail(result.ErrorCode ?? "INVALID_TOKEN");
        }

        var ticket = new AuthenticationTicket(result.Principal, Scheme.Name);
        return AuthenticateResult.Success(ticket);
    }

    protected override async Task HandleChallengeAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status401Unauthorized;
        Response.ContentType = "application/problem+json";
        Response.Headers["WWW-Authenticate"] = "Bearer realm=\"ticketflow\"";

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status401Unauthorized,
            Title = "Authentication failed.",
            Detail = "A valid, non-revoked RS256 or ES256 bearer token is required.",
            Type = "https://tools.ietf.org/html/rfc9457",
            Instance = Request.Path
        };

        await JsonSerializer.SerializeAsync(Response.Body, problem, cancellationToken: Context.RequestAborted);
    }

    protected override async Task HandleForbiddenAsync(AuthenticationProperties properties)
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        Response.ContentType = "application/problem+json";

        var problem = new ProblemDetails
        {
            Status = StatusCodes.Status403Forbidden,
            Title = "Access denied.",
            Detail = "You do not have sufficient permissions to access this resource.",
            Type = "https://tools.ietf.org/html/rfc9457",
            Instance = Request.Path
        };

        await JsonSerializer.SerializeAsync(Response.Body, problem, cancellationToken: Context.RequestAborted);
    }
}
