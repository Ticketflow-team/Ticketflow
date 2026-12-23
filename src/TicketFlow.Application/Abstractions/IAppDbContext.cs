namespace TicketFlow.Application.Abstractions;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Domain.Audit;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Fraud;
using TicketFlow.Domain.Identity;
using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;

public interface IAppDbContext
{
    DbSet<Event> Events { get; }
    DbSet<TicketType> TicketTypes { get; }
    DbSet<Order> Orders { get; }
    DbSet<OrderItem> OrderItems { get; }
    DbSet<Ticket> Tickets { get; }
    DbSet<TicketScan> TicketScans { get; }
    DbSet<WebhookEvent> WebhookEvents { get; }
    DbSet<AuditEntry> AuditLog { get; }
    DbSet<FraudScore> FraudScores { get; }
    DbSet<CustomerProfile> CustomerProfiles { get; }

    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
