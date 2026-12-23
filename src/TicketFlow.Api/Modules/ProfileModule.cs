namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Application.Identity;

/// <summary>
/// Tranche verticale Profil client (« Mon compte ») : <c>GET</c>/<c>PUT /api/me/profile</c>.
/// Strictement <see cref="AuthorizationPolicies.ClientOnly"/> et scopé au <c>UserId</c> du jeton
/// (anti-BOLA T05/T09) — un client ne peut consulter ou modifier que son propre profil.
/// </summary>
public static class ProfileModule
{
    public static IServiceCollection AddProfileModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ICustomerProfileService, CustomerProfileService>();
        return services;
    }

    public static IEndpointRouteBuilder MapProfileModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        var group = app.MapGroup("/api/me/profile")
            .WithTags("Profile")
            .RequireAuthorization(AuthorizationPolicies.ClientOnly);

        // GET /api/me/profile → 200 ProfileDetailsDto (profil par défaut si pas encore créé).
        group.MapGet("/", async (
            ICurrentUser currentUser,
            ICustomerProfileService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            var userId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await service.GetAsync(userId, ct));
        }).WithName("GetMyProfile");

        // PUT /api/me/profile → 200 ProfileDetailsDto (upsert validé) / 400 ProblemDetails.
        group.MapPut("/", async (
            UpdateProfileDto dto,
            ICurrentUser currentUser,
            ICustomerProfileService service,
            HttpContext http,
            CancellationToken ct) =>
        {
            http.Response.Headers.CacheControl = "no-store";

            var userId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(userId))
            {
                return Results.Unauthorized();
            }

            var result = await service.UpdateAsync(userId, dto, ct);
            if (result.IsFailure)
            {
                return Results.Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: result.ErrorCode ?? "PROFILE_UPDATE_ERROR",
                    detail: result.Error,
                    type: "https://tools.ietf.org/html/rfc9457",
                    instance: http.Request.Path);
            }

            return Results.Ok(result.Value);
        }).WithName("UpdateMyProfile");

        return app;
    }
}
