namespace TicketFlow.Infrastructure.Persistence.Configurations;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TicketFlow.Domain.Audit;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Fraud;
using TicketFlow.Domain.Identity;
using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;

public sealed class EventConfiguration : IEntityTypeConfiguration<Event>
{
    public void Configure(EntityTypeBuilder<Event> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(e => e.Id);
        builder.Property(e => e.OrganizerId).HasMaxLength(128).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(200).IsRequired();
        builder.HasMany(e => e.TicketTypes).WithOne(t => t.Event).HasForeignKey(t => t.EventId);
    }
}

public sealed class TicketTypeConfiguration : IEntityTypeConfiguration<TicketType>
{
    public void Configure(EntityTypeBuilder<TicketType> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.Name).HasMaxLength(100).IsRequired();
        builder.Property(t => t.Currency).HasMaxLength(3).IsRequired();
    }
}

public sealed class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(o => o.Id);
        builder.Property(o => o.BuyerId).HasMaxLength(128).IsRequired();
        builder.Property(o => o.Currency).HasMaxLength(3).IsRequired();
        builder.Property(o => o.IdempotencyKey).HasMaxLength(128).IsRequired();
        builder.HasIndex(o => o.IdempotencyKey).IsUnique();
        builder.HasMany(o => o.Items).WithOne(i => i.Order).HasForeignKey(i => i.OrderId);
    }
}

public sealed class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(i => i.Id);
    }
}

public sealed class WebhookEventConfiguration : IEntityTypeConfiguration<WebhookEvent>
{
    public void Configure(EntityTypeBuilder<WebhookEvent> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(w => w.ExternalId);
        builder.Property(w => w.ExternalId).HasMaxLength(128);
        builder.Property(w => w.Type).HasMaxLength(128).IsRequired();
    }
}

public sealed class TicketConfiguration : IEntityTypeConfiguration<Ticket>
{
    public void Configure(EntityTypeBuilder<Ticket> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(t => t.Id);
        builder.Property(t => t.OwnerId).HasMaxLength(128).IsRequired();
        builder.Property(t => t.SigningKeyId).HasMaxLength(64).IsRequired();
        builder.Property(t => t.RotationSecret).HasMaxLength(256).IsRequired();
        builder.HasMany(t => t.Scans).WithOne(s => s.Ticket).HasForeignKey(s => s.TicketId);
    }
}

public sealed class TicketScanConfiguration : IEntityTypeConfiguration<TicketScan>
{
    public void Configure(EntityTypeBuilder<TicketScan> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(s => s.Id);
        builder.Property(s => s.ControllerId).HasMaxLength(128).IsRequired();
    }
}

public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(a => a.Seq);
        builder.Property(a => a.Actor).HasMaxLength(128).IsRequired();
        builder.Property(a => a.Action).HasMaxLength(128).IsRequired();
        builder.Property(a => a.EntityType).HasMaxLength(64).IsRequired();
        builder.Property(a => a.EntityId).HasMaxLength(128).IsRequired();
        builder.Property(a => a.PrevHash).HasMaxLength(64).IsRequired();
        builder.Property(a => a.Hash).HasMaxLength(64).IsRequired();
    }
}

public sealed class FraudScoreConfiguration : IEntityTypeConfiguration<FraudScore>
{
    public void Configure(EntityTypeBuilder<FraudScore> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(f => f.OrderId);
        builder.Property(f => f.Decision).HasMaxLength(32).IsRequired();
        builder.Property(f => f.Explanation).HasMaxLength(2048).IsRequired();
    }
}

public sealed class CustomerProfileConfiguration : IEntityTypeConfiguration<CustomerProfile>
{
    public void Configure(EntityTypeBuilder<CustomerProfile> builder)
    {
        ArgumentNullException.ThrowIfNull(builder);
        builder.HasKey(p => p.Id);
        builder.Property(p => p.UserId).HasMaxLength(128).IsRequired();
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.Property(p => p.DisplayName).HasMaxLength(120).IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(32);
        builder.Property(p => p.City).HasMaxLength(100);
        builder.Property(p => p.Country).HasMaxLength(2);
        builder.Property(p => p.PreferredLanguage).HasMaxLength(5).IsRequired();
    }
}
