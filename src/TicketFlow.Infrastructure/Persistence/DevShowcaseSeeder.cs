namespace TicketFlow.Infrastructure.Persistence;

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Domain.Catalog;

/// <summary>
/// Jeu de démonstration (Development uniquement). Insère des événements publiés et leurs types de
/// billets dont les identifiants correspondent EXACTEMENT au catalogue vitrine du front
/// (<c>SHOWCASE_EVENTS</c> dans <c>src/data/mockData.ts</c>), afin que le parcours d'achat crée de
/// vraies commandes en base en mode sandbox (passerelle factice tant qu'aucune clé Stripe n'est
/// configurée). Idempotent : ne fait rien si la table des événements contient déjà des lignes.
/// Ne doit jamais être exécuté hors Development.
/// </summary>
public static class DevShowcaseSeeder
{
    /// <summary>
    /// Seede le catalogue de démonstration si la base n'en contient pas encore.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(db);

        if (await db.Events.AnyAsync(ct).ConfigureAwait(false))
        {
            return;
        }

        db.Events.AddRange(BuildEvents());
        await db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    private static IReadOnlyList<Event> BuildEvents() =>
    [
        Evt("01941234-0001-7000-8000-000000000001", "org-marrakech-arts",
            "Gnawa & Atlas Soundscapes Live", "2026-12-28T20:30:00Z",
            Tt("01941234-1001-7000-8000-000000000001", "General Admission", 25000, 180),
            Tt("01941234-1002-7000-8000-000000000002", "VIP Courtyard", 65000, 24)),

        Evt("01941234-0002-7000-8000-000000000002", "org-sec-summit",
            "Maghreb DevSecOps & Cloud Summit 2026", "2027-01-14T09:00:00Z",
            Tt("01941234-2001-7000-8000-000000000001", "Student / Researcher", 12000, 320),
            Tt("01941234-2002-7000-8000-000000000002", "Enterprise Security Pass", 89000, 45)),

        Evt("01941234-0003-7000-8000-000000000003", "org-casa-jazz",
            "Casablanca Midnight Jazz Sessions", "2027-01-22T21:00:00Z",
            Tt("01941234-3001-7000-8000-000000000001", "Balcony Seat", 18000, 92),
            Tt("01941234-3002-7000-8000-000000000002", "Front Stage Table", 45000, 12)),

        Evt("01941234-0004-7000-8000-000000000004", "org-rabat-arts",
            "Spatial Craft & Light Biennial", "2027-02-05T10:00:00Z",
            Tt("01941234-4001-7000-8000-000000000001", "Timed Entry Pass", 9500, 240),
            Tt("01941234-4002-7000-8000-000000000002", "Curator Guided Tour", 28000, 18)),

        Evt("01941234-0005-7000-8000-000000000005", "org-tangier-symphony",
            "Midnight Acoustic Philharmonic", "2027-02-18T20:00:00Z",
            Tt("01941234-5001-7000-8000-000000000001", "Orchestra Tier", 22000, 140),
            Tt("01941234-5002-7000-8000-000000000002", "Royal Box", 54000, 8)),

        Evt("01941234-0006-7000-8000-000000000006", "org-sec-summit",
            "Zero-Trust & Passkey Engineering Workshop", "2027-03-03T13:30:00Z",
            Tt("01941234-6001-7000-8000-000000000001", "Hands-On Seat", 15000, 60),
            Tt("01941234-6002-7000-8000-000000000002", "Team Bundle (3 Seats)", 39000, 10)),
    ];

    private static Event Evt(
        string id,
        string organizerId,
        string title,
        string startsAtIso,
        params TicketType[] ticketTypes)
    {
        var eventId = Guid.Parse(id);
        foreach (var tt in ticketTypes)
        {
            tt.EventId = eventId;
        }

        return new Event
        {
            Id = eventId,
            OrganizerId = organizerId,
            Title = title,
            StartsAt = DateTimeOffset.Parse(startsAtIso, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
            Status = EventStatus.Published,
            TicketTypes = ticketTypes,
        };
    }

    private static TicketType Tt(string id, string name, long priceCents, int quantity) => new()
    {
        Id = Guid.Parse(id),
        Name = name,
        PriceCents = priceCents,
        Currency = "MAD",
        Quantity = quantity,
    };
}
