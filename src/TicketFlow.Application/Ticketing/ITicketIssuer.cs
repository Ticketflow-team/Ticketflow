namespace TicketFlow.Application.Ticketing;

using TicketFlow.Domain.Ordering;
using TicketFlow.Domain.Ticketing;

/// <summary>
/// Issues cryptographic rotating-QR tickets for a paid order (UC5 / DEV-20 / T25).
/// Idempotent: repeated calls for the same order do not duplicate tickets.
/// </summary>
public interface ITicketIssuer
{
    /// <summary>
    /// Creates one <see cref="Ticket"/> per unit purchased in <paramref name="order"/> when the order is
    /// <see cref="OrderStatus.Paid"/>. Returns existing tickets if already issued for that order.
    /// </summary>
    Task<IReadOnlyList<Ticket>> IssueForPaidOrderAsync(
        Order order,
        bool saveChanges = true,
        CancellationToken ct = default);
}
