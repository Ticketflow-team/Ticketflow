namespace TicketFlow.Application.Admin;

using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;

/// <summary>
/// Commande de remboursement back-office (DEV-21 / UC8). <paramref name="Reason"/> est obligatoire
/// (traçabilité des actions admin) ; <paramref name="IdempotencyKey"/> est propagée au PSP (anti-double-remboursement) ;
/// <paramref name="Actor"/> (DEV-22) identifie l'admin pour le journal d'audit chaîné.
/// </summary>
public sealed record RefundOrderCommand(Guid OrderId, string Reason, string IdempotencyKey, string Actor = "system");

/// <summary>Cas d'usage : rembourser une commande payée. Réservé au rôle admin au niveau de l'endpoint.</summary>
public interface IRefundOrderHandler
{
    Task<Result<RefundResultDto>> HandleAsync(RefundOrderCommand command, CancellationToken ct = default);
}
