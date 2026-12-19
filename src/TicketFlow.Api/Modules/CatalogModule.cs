namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Catalog;
using TicketFlow.Application.Identity;
using TicketFlow.Infrastructure.Catalog;

/// <summary>
/// Tranche verticale Catalogue (owner A) : endpoints PUBLICS de recherche/détail (UC2 / DEV-12)
/// et espace ORGANISATEUR (mes événements + revenus, UC7 / DEV-13).
/// Suit le pattern modulaire §4.3 : DI + mapping dans le fichier du propriétaire de la feature.
/// </summary>
public static class CatalogModule
{
    private const int DefaultPageSize = 20;

    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ICatalogQueries, CatalogQueries>();
        services.AddScoped<IOrganizerQueries, OrganizerQueries>();
        return services;
    }

    public static IEndpointRouteBuilder MapCatalogModule(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        // Catalogue public : hors deny-by-default (AllowAnonymous sur tout le groupe).
        var group = app.MapGroup("/api/events").WithTags("Catalog").AllowAnonymous();

        // GET /api/events?q=&page=  → 200 [EventSummaryDto]
        group.MapGet("/", async (
            string? q,
            int? page,
            ICatalogQueries queries,
            CancellationToken ct) =>
        {
            var items = await queries.SearchPublishedEventsAsync(q, page ?? 1, DefaultPageSize, ct);
            return Results.Ok(items);
        }).WithName("SearchEvents");

        // GET /api/events/{id} → 200 EventDto / 404
        group.MapGet("/{id:guid}", async (
            Guid id,
            ICatalogQueries queries,
            CancellationToken ct) =>
        {
            var dto = await queries.GetPublicEventAsync(id, ct);
            return dto is null ? Results.NotFound() : Results.Ok(dto);
        }).WithName("GetEvent");

        // ── Espace organisateur (UC7 / DEV-13) : OrganizerOnly, scoppé au porteur du jeton ──
        var organizer = app.MapGroup("/api/organizer")
            .WithTags("Organizer")
            .RequireAuthorization(AuthorizationPolicies.OrganizerOnly);

        // GET /api/organizer/events → 200 [EventDto] (mes événements, tous statuts)
        organizer.MapGet("/events", async (
            ICurrentUser currentUser,
            IOrganizerQueries queries,
            CancellationToken ct) =>
        {
            var organizerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(organizerId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await queries.GetOrganizerEventsAsync(organizerId, ct));
        }).WithName("GetOrganizerEvents");

        // GET /api/organizer/revenue → 200 RevenueDto (T11 : revenus serveur, commandes Paid)
        organizer.MapGet("/revenue", async (
            ICurrentUser currentUser,
            IOrganizerQueries queries,
            CancellationToken ct) =>
        {
            var organizerId = currentUser.UserId;
            if (string.IsNullOrWhiteSpace(organizerId))
            {
                return Results.Unauthorized();
            }

            return Results.Ok(await queries.GetOrganizerRevenueAsync(organizerId, ct));
        }).WithName("GetOrganizerRevenue");

        return app;
    }
}
