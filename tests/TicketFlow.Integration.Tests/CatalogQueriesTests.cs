namespace TicketFlow.Integration.Tests;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Domain.Catalog;
using TicketFlow.Infrastructure.Catalog;

/// <summary>
/// Tests d'intégration DEV-12 (catalogue public) contre un vrai PostgreSQL.
/// Chaque test travaille dans une transaction annulée (rollback) → aucune pollution de la base.
/// </summary>
public sealed class CatalogQueriesTests : IClassFixture<PostgresFixture>
{
    private readonly PostgresFixture _fixture;

    public CatalogQueriesTests(PostgresFixture fixture) => _fixture = fixture;

    [SkippableFact]
    public async Task Search_ReturnsOnlyPublished_AsSummaryDto()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var marker = $"IT-{Guid.NewGuid():N}";
        var published = new Event { OrganizerId = "org-1", Title = $"{marker} Concert", StartsAt = DateTimeOffset.UtcNow.AddDays(10), Status = EventStatus.Published };
        var draft = new Event { OrganizerId = "org-1", Title = $"{marker} Brouillon", StartsAt = DateTimeOffset.UtcNow.AddDays(5), Status = EventStatus.Draft };
        ctx.Events.AddRange(published, draft);
        await ctx.SaveChangesAsync();

        var queries = new CatalogQueries(ctx);
        var results = await queries.SearchPublishedEventsAsync(marker, page: 1, pageSize: 20);

        // Seul l'événement publié ressort (le brouillon ne fuite pas), projeté en DTO de sortie.
        Assert.Single(results);
        Assert.Equal(published.Id, results[0].Id);
        Assert.Equal("Published", results[0].Status);
        Assert.Contains("Concert", results[0].Title, StringComparison.Ordinal);

        await tx.RollbackAsync();
    }

    [SkippableFact]
    public async Task GetPublicEvent_PublishedReturnsDto_DraftReturnsNull()
    {
        Skip.IfNot(_fixture.Available, _fixture.SkipReason);
        await using var ctx = _fixture.CreateContext();
        await using var tx = await ctx.Database.BeginTransactionAsync();

        var ev = new Event { OrganizerId = "org-7", Title = $"IT-{Guid.NewGuid():N} Festival", StartsAt = DateTimeOffset.UtcNow.AddDays(20), Status = EventStatus.Published };
        ev.TicketTypes.Add(new TicketType { Name = "VIP", PriceCents = 5000, Currency = "MAD", Quantity = 100, SoldCount = 10 });
        var draft = new Event { OrganizerId = "org-7", Title = $"IT-{Guid.NewGuid():N} Cache", StartsAt = DateTimeOffset.UtcNow.AddDays(3), Status = EventStatus.Draft };
        ctx.Events.AddRange(ev, draft);
        await ctx.SaveChangesAsync();

        var queries = new CatalogQueries(ctx);

        var publishedDto = await queries.GetPublicEventAsync(ev.Id);
        Assert.NotNull(publishedDto);
        Assert.Equal("org-7", publishedDto!.OrganizerId);
        var ticketType = Assert.Single(publishedDto.TicketTypes);
        Assert.Equal("VIP", ticketType.Name);
        Assert.Equal(90, ticketType.AvailableQuantity); // 100 - 10 vendus

        // Un brouillon n'est jamais visible publiquement → null (l'endpoint renverra 404).
        Assert.Null(await queries.GetPublicEventAsync(draft.Id));

        await tx.RollbackAsync();
    }
}
