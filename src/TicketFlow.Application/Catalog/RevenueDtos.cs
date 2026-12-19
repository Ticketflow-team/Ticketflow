namespace TicketFlow.Application.Catalog;

/// <summary>
/// Revenus agrégés d'un organisateur (UC7 / DEV-13). Calculés exclusivement côté serveur
/// à partir des commandes <c>Paid</c> (menace T11 : le client ne dicte jamais un montant).
/// Montants en centimes (entiers) pour éviter toute erreur de flottant.
/// </summary>
public sealed record RevenueDto(
    long TotalRevenueCents,
    string Currency,
    int PaidOrders,
    int TicketsSold,
    IReadOnlyList<EventRevenueDto> ByEvent);

/// <summary>Détail des revenus pour un événement de l'organisateur.</summary>
public sealed record EventRevenueDto(
    Guid EventId,
    string Title,
    string Status,
    long RevenueCents,
    int PaidOrders,
    int TicketsSold);
