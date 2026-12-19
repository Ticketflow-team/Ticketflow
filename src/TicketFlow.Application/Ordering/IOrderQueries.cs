namespace TicketFlow.Application.Ordering;

using TicketFlow.Application.Contracts;

/// <summary>
/// Requêtes de lecture des commandes (UC3 / DEV-14). Scoppées à l'acheteur courant (dérivé du jeton)
/// → un client ne voit que SES commandes (anti-BOLA / T08). Ne renvoie que des DTO.
/// </summary>
public interface IOrderQueries
{
    Task<IReadOnlyList<OrderDto>> GetMyOrdersAsync(string buyerId, CancellationToken ct = default);
}
