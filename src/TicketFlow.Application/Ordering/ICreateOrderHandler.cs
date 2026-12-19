namespace TicketFlow.Application.Ordering;

using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;

/// <summary>
/// Commande de création d'une commande (UC3 / DEV-14). <b>Aucun champ montant</b> : le total est
/// recalculé côté serveur (T01 / T02). <paramref name="BuyerId"/> et <paramref name="IdempotencyKey"/>
/// sont dérivés du contexte serveur (jeton + en-tête), jamais du corps de requête.
/// </summary>
public sealed record CreateOrderCommand(
    string BuyerId,
    Guid EventId,
    IReadOnlyList<OrderLineDto> Items,
    string IdempotencyKey);

/// <summary>
/// Cas d'usage : crée une commande <c>Pending</c> dont le montant est calculé autoritairement serveur.
/// </summary>
public interface ICreateOrderHandler
{
    Task<Result<OrderDto>> HandleAsync(CreateOrderCommand command, CancellationToken ct = default);
}
