namespace TicketFlow.Application.Ordering;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Ordering;

/// <summary>
/// Cas d'usage de création de commande (DEV-14 / UC3). Vit dans Application : aucune dépendance
/// provider-spécifique, seulement le port <see cref="IAppDbContext"/> + le domaine.
/// Le montant est TOUJOURS recalculé serveur via <see cref="Order.RecalculateTotal"/> (T01 / T02) :
/// le client ne peut pas transmettre de montant (le DTO d'entrée n'en a pas).
/// </summary>
public sealed class CreateOrderHandler : ICreateOrderHandler
{
    private readonly IAppDbContext _db;
    private readonly IClock _clock;
    private readonly IPaymentGateway _paymentGateway;

    public CreateOrderHandler(IAppDbContext db, IClock clock, IPaymentGateway paymentGateway)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);
        ArgumentNullException.ThrowIfNull(paymentGateway);
        _db = db;
        _clock = clock;
        _paymentGateway = paymentGateway;
    }

    public async Task<Result<OrderDto>> HandleAsync(CreateOrderCommand command, CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.Items is null || command.Items.Count == 0)
        {
            return Result.Fail<OrderDto>("EMPTY_ORDER", "Order must contain at least one item.");
        }

        // 1. L'événement doit exister et être ouvert à la vente (Published).
        var eventExists = await _db.Events.AsNoTracking()
            .AnyAsync(e => e.Id == command.EventId && e.Status == EventStatus.Published, ct)
            .ConfigureAwait(false);
        if (!eventExists)
        {
            return Result.Fail<OrderDto>("EVENT_NOT_AVAILABLE", "Event does not exist or is not open for sale.");
        }

        // 2. Charger les types de billets demandés (doivent appartenir à cet événement).
        var requestedIds = command.Items.Select(i => i.TicketTypeId).Distinct().ToList();
        var ticketTypes = await _db.TicketTypes.AsNoTracking()
            .Where(t => t.EventId == command.EventId && requestedIds.Contains(t.Id))
            .ToListAsync(ct)
            .ConfigureAwait(false);
        var byId = ticketTypes.ToDictionary(t => t.Id);

        // 3. Valider chaque ligne + disponibilité (sans décrémenter : la réservation se fait au paiement, DEV-16).
        var lines = new List<(TicketType Type, int Quantity)>(command.Items.Count);
        foreach (var item in command.Items)
        {
            if (item.Quantity <= 0)
            {
                return Result.Fail<OrderDto>("INVALID_QUANTITY", "Order item quantity must be positive.");
            }

            if (!byId.TryGetValue(item.TicketTypeId, out var ticketType))
            {
                return Result.Fail<OrderDto>("TICKET_TYPE_NOT_FOUND", "A requested ticket type does not belong to this event.");
            }

            if (item.Quantity > ticketType.AvailableQuantity)
            {
                return Result.Fail<OrderDto>("INSUFFICIENT_INVENTORY", "Not enough tickets available.");
            }

            lines.Add((ticketType, item.Quantity));
        }

        // 4. Construire la commande et laisser le DOMAINE calculer le montant autoritaire.
        var order = new Order
        {
            BuyerId = command.BuyerId,
            EventId = command.EventId,
            Status = OrderStatus.Pending,
            IdempotencyKey = command.IdempotencyKey,
            CreatedAt = _clock.UtcNow,
        };

        var total = order.RecalculateTotal(lines);
        if (total.IsFailure)
        {
            return Result.Fail<OrderDto>(total.ErrorCode!, total.Error!);
        }

        // 5. Créer le PaymentIntent (montant serveur), idempotent, et l'attacher à la commande (DEV-16).
        var intent = await _paymentGateway
            .CreatePaymentIntentAsync(order.AmountCents, order.Currency, order.Id, command.IdempotencyKey, ct)
            .ConfigureAwait(false);
        if (intent.IsFailure)
        {
            return Result.Fail<OrderDto>(intent.ErrorCode!, intent.Error!);
        }

        var attached = order.AttachPaymentIntent(intent.Value!.PaymentIntentId);
        if (attached.IsFailure)
        {
            return Result.Fail<OrderDto>(attached.ErrorCode!, attached.Error!);
        }

        _db.Orders.Add(order);

        try
        {
            await _db.SaveChangesAsync(ct).ConfigureAwait(false);
        }
        catch (DbUpdateException)
        {
            // Rempart contre un doublon d'Idempotency-Key ayant échappé au middleware (index unique DB).
            return Result.Fail<OrderDto>("DUPLICATE_ORDER", "An order with this Idempotency-Key already exists.");
        }

        // clientSecret renvoyé au client pour confirmer le paiement côté Stripe (DEV-16).
        return Result.Ok(new OrderDto(
            order.Id,
            order.Status.ToString(),
            order.AmountCents,
            order.Currency,
            intent.Value.ClientSecret,
            order.CreatedAt));
    }
}
