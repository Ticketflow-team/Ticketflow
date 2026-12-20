namespace TicketFlow.Application.Webhooks;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ticketing;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Ordering;

/// <summary>
/// Implémentation du traitement de webhook PSP (DEV-17).
///
/// Étapes, dans l'ordre (fail-closed) :
/// <list type="number">
///   <item>Vérifier la signature (HMAC temps constant + fenêtre 5 min). Invalide → <c>INVALID_SIGNATURE</c> (401).</item>
///   <item>Dédupliquer par <see cref="WebhookEvent.ExternalId"/> (= PK). Déjà vu → ignoré (idempotent, T04).</item>
///   <item>Si <c>payment_intent.succeeded</c> : charger la commande et <see cref="Order.MarkAsPaid"/>
///         (réconciliation montant/devise ; un écart laisse la commande impayée, T03).</item>
/// </list>
/// </summary>
public sealed class ProcessPspWebhookHandler : IPspWebhookHandler
{
    private const string PaymentSucceeded = "payment_intent.succeeded";

    private readonly IAppDbContext _db;
    private readonly IPaymentGateway _gateway;
    private readonly IClock _clock;
    private readonly ITicketIssuer? _ticketIssuer;
    private readonly IAuditLog? _auditLog;

    public ProcessPspWebhookHandler(
        IAppDbContext db,
        IPaymentGateway gateway,
        IClock clock,
        ITicketIssuer? ticketIssuer = null,
        IAuditLog? auditLog = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(gateway);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _gateway = gateway;
        _clock = clock;
        _ticketIssuer = ticketIssuer;
        _auditLog = auditLog;
    }

    public async Task<Result> HandleAsync(string rawPayload, string signatureHeader, CancellationToken ct = default)
    {
        // 1. Authenticité : signature + fenêtre. Le gateway ne lève jamais.
        var verification = _gateway.VerifyWebhook(rawPayload, signatureHeader);
        if (!verification.Valid || string.IsNullOrEmpty(verification.EventId))
        {
            return Result.Fail("INVALID_SIGNATURE", "Webhook signature verification failed.");
        }

        // 2. Anti-rejeu (T04) : l'ExternalId est la clé primaire → unicité native.
        var alreadySeen = await _db.WebhookEvents.AsNoTracking()
            .AnyAsync(w => w.ExternalId == verification.EventId, ct)
            .ConfigureAwait(false);
        if (alreadySeen)
        {
            return Result.Ok(); // rejeu ignoré, idempotent
        }

        var webhookEvent = new WebhookEvent
        {
            ExternalId = verification.EventId,
            Type = verification.Type ?? string.Empty,
            ReceivedAt = _clock.UtcNow,
            Processed = false,
        };
        _db.WebhookEvents.Add(webhookEvent);

        // 3. Réconciliation (T03) : seul un montant/devise exact fait passer la commande à Paid.
        Guid? paidOrderId = null;
        if (verification.Type == PaymentSucceeded && verification.OrderId is Guid orderId)
        {
            var order = await _db.Orders
                .FirstOrDefaultAsync(o => o.Id == orderId, ct)
                .ConfigureAwait(false);

            if (order is not null &&
                order.MarkAsPaid(verification.AmountCents, verification.Currency, _clock.UtcNow).IsSuccess)
            {
                webhookEvent.Processed = true;
                paidOrderId = order.Id;

                // DEV-20 : émission atomique des billets dès confirmation du paiement (même transaction DB).
                if (_ticketIssuer is not null)
                {
                    await _ticketIssuer.IssueForPaidOrderAsync(order, saveChanges: false, ct)
                        .ConfigureAwait(false);
                }
            }
            // Écart de montant/devise (AMOUNT_MISMATCH) ou commande déjà payée : fail-closed.
            // On enregistre l'événement (pour la dédup et l'audit) sans marquer la commande payée.
        }

        try
        {
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Course sur la PK (deux livraisons simultanées du même event) → rejeu ignoré.
            return Result.Ok();
        }

        // DEV-22 : trace la transition Paid dans le journal d'audit chaîné (après commit de la réconciliation).
        if (paidOrderId is Guid auditedOrderId && _auditLog is not null)
        {
            await _auditLog.AppendAsync(
                actor: $"psp:{verification.EventId}",
                action: "ORDER_PAID",
                entityType: nameof(Order),
                entityId: auditedOrderId.ToString("D"),
                data: new { verification.AmountCents, verification.Currency, EventId = verification.EventId },
                ct).ConfigureAwait(false);
        }

        return Result.Ok();
    }
}
