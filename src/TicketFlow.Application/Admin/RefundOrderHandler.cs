namespace TicketFlow.Application.Admin;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Ordering;

/// <summary>
/// Remboursement back-office (DEV-21 / UC8 — menace T09). Vit dans Application : seulement le port
/// <see cref="IAppDbContext"/> + le port PSP <see cref="IPaymentGateway"/> + le domaine.
/// <para>
/// Ordre fail-closed : on refuse <b>avant</b> tout appel PSP si la commande n'est pas <c>Paid</c> ; on ne
/// bascule l'état <c>Paid → Refunded</c> (<see cref="Order.Refund"/>) qu'<b>après</b> un remboursement PSP réussi.
/// Si le PSP refuse, aucune écriture en base (la commande reste <c>Paid</c>). L'autorisation (rôle admin)
/// est appliquée à la frontière HTTP via la policy <c>AdminOnly</c>, pas ici.
/// </para>
/// </summary>
public sealed class RefundOrderHandler : IRefundOrderHandler
{
    private readonly IAppDbContext _db;
    private readonly IPaymentGateway _paymentGateway;
    private readonly IAuditLog? _auditLog;

    public RefundOrderHandler(IAppDbContext db, IPaymentGateway paymentGateway, IAuditLog? auditLog = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(paymentGateway);
        _db = db;
        _paymentGateway = paymentGateway;
        _auditLog = auditLog;
    }

    public async Task<Result<RefundResultDto>> HandleAsync(RefundOrderCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (string.IsNullOrWhiteSpace(command.Reason))
        {
            return Result.Fail<RefundResultDto>("INVALID_REASON", "Un motif de remboursement est obligatoire.");
        }

        var order = await _db.Orders.FirstOrDefaultAsync(o => o.Id == command.OrderId, ct).ConfigureAwait(false);
        if (order is null)
        {
            return Result.Fail<RefundResultDto>("ORDER_NOT_FOUND", "Commande introuvable.");
        }

        // Fail-closed : on ne contacte le PSP que pour une commande effectivement payée.
        if (order.Status != OrderStatus.Paid)
        {
            return Result.Fail<RefundResultDto>(
                "INVALID_TRANSITION",
                $"Seule une commande payée peut être remboursée (état actuel : {order.Status}).");
        }

        if (string.IsNullOrWhiteSpace(order.PaymentIntentId))
        {
            return Result.Fail<RefundResultDto>("NO_PAYMENT_INTENT", "Aucun PaymentIntent rattaché à la commande.");
        }

        var refund = await _paymentGateway
            .RefundAsync(order.PaymentIntentId, order.AmountCents, command.IdempotencyKey, ct)
            .ConfigureAwait(false);
        if (refund.IsFailure)
        {
            // Le PSP a refusé → aucune mutation d'état persistée.
            return Result.Fail<RefundResultDto>(refund.ErrorCode!, refund.Error!);
        }

        // Transition de domaine (garde-fou Paid → Refunded ; redondant mais défensif).
        var transition = order.Refund();
        if (transition.IsFailure)
        {
            return Result.Fail<RefundResultDto>(transition.ErrorCode!, transition.Error!);
        }

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);

        // DEV-22 : trace la transition dans le journal d'audit chaîné (après commit de la transition).
        if (_auditLog is not null)
        {
            await _auditLog.AppendAsync(
                actor: command.Actor,
                action: "ORDER_REFUNDED",
                entityType: nameof(Order),
                entityId: order.Id.ToString("D"),
                data: new { order.AmountCents, order.Currency, refund.Value!.RefundId, command.Reason },
                ct).ConfigureAwait(false);
        }

        return Result.Ok(new RefundResultDto(
            order.Id,
            order.Status.ToString(),
            refund.Value!.RefundId,
            order.AmountCents,
            order.Currency));
    }
}
