namespace TicketFlow.Application.Ticketing;

using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;

/// <summary>
/// Server-authoritative ticket issuer (UC5 / DEV-20 / T25).
/// Issues tickets strictly for <see cref="OrderStatus.Paid"/> orders, binding each ticket to a
/// unique 256-bit cryptographic <see cref="Ticket.RotationSecret"/> and the active signing key ID.
/// </summary>
public sealed class TicketIssuer : ITicketIssuer
{
    private const int RotationSecretByteLength = 32;

    private readonly IAppDbContext _db;
    private readonly ITicketKeyStore _keyStore;
    private readonly IClock _clock;

    public TicketIssuer(IAppDbContext db, ITicketKeyStore keyStore, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(keyStore);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _keyStore = keyStore;
        _clock = clock;
    }

    public async Task<IReadOnlyList<Ticket>> IssueForPaidOrderAsync(
        Order order,
        bool saveChanges = true,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(order);

        // Fail-closed : aucun billet ne peut être émis pour une commande non payée.
        if (order.Status != OrderStatus.Paid)
        {
            return [];
        }

        // Idempotence : si des billets existent déjà pour cette commande, ne pas les dupliquer.
        var existing = await _db.Tickets
            .Where(t => t.OrderId == order.Id)
            .ToListAsync(ct)
            .ConfigureAwait(false);
        if (existing.Count > 0)
        {
            return existing;
        }

        var items = order.Items.Count > 0
            ? [.. order.Items]
            : await _db.OrderItems.AsNoTracking()
                .Where(i => i.OrderId == order.Id)
                .ToListAsync(ct)
                .ConfigureAwait(false);

        if (items.Count == 0)
        {
            return [];
        }

        var now = _clock.UtcNow;
        var activeKeyId = _keyStore.ActiveKeyId;
        var created = new List<Ticket>();

        foreach (var item in items)
        {
            if (item.Quantity <= 0)
            {
                continue;
            }

            for (var i = 0; i < item.Quantity; i++)
            {
                var ticket = new Ticket
                {
                    OrderId = order.Id,
                    OwnerId = order.BuyerId,
                    SigningKeyId = activeKeyId,
                    Status = TicketStatus.Valid,
                    RotationSecret = GenerateRotationSecret(),
                    IssuedAt = now,
                };
                _db.Tickets.Add(ticket);
                created.Add(ticket);
            }
        }

        if (saveChanges && created.Count > 0)
        {
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }

        return created;
    }

    private static string GenerateRotationSecret()
    {
        var bytes = RandomNumberGenerator.GetBytes(RotationSecretByteLength);
        try
        {
            return Convert.ToBase64String(bytes)
                .TrimEnd('=')
                .Replace('+', '-')
                .Replace('/', '_');
        }
        finally
        {
            CryptographicOperations.ZeroMemory(bytes);
        }
    }
}
