namespace TicketFlow.Api.Modules;

using TicketFlow.Application.Catalog;
using TicketFlow.Infrastructure.Catalog;

/// <summary>
/// Tranche verticale Catalogue (UC2 / DEV-12, owner A) — endpoints PUBLICS de recherche/détail.
/// Suit le pattern modulaire §4.3 : DI + mapping dans le fichier du propriétaire de la feature.
/// </summary>
public static class CatalogModule
{
    private const int DefaultPageSize = 20;

    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);
        services.AddScoped<ICatalogQueries, CatalogQueries>();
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

        return app;
    }
}
