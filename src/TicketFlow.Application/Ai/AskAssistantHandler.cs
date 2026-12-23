namespace TicketFlow.Application.Ai;

using System.Globalization;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Catalog;
using TicketFlow.Domain.Common;

/// <summary>
/// Handler du chatbot d'assistance client (purpose <see cref="LlmPurposes.AssistantAnswer"/>).
/// Construit un contexte ANCRÉ (FAQ, événements publiés, commandes de l'utilisateur scopées par
/// <see cref="ICurrentUser.UserId"/> — anti-BOLA) puis délègue à la passerelle LLM sécurisée DEV-23.
/// Lecture seule : aucune écriture ni action métier. En cas d'indisponibilité de la passerelle,
/// renvoie un repli déterministe (<c>UsedAi = false</c>) pour que l'UI reste fonctionnelle.
/// </summary>
public sealed class AskAssistantHandler : IAssistantService
{
    private const int MaxMessageChars = 800;
    private const int MaxEventsInContext = 8;
    private const int MaxOrdersInContext = 5;

    private static readonly IReadOnlyList<object> Faq =
    [
        new { q = "Comment fonctionne mon billet ?", a = "Chaque billet est un QR code signé (Ed25519) qui tourne toutes les 30 secondes. Présentez « Ouvrir le QR » depuis votre billet à l'entrée." },
        new { q = "Comment payer ?", a = "Le paiement est sécurisé par Stripe (cartes). Le montant est recalculé côté serveur ; vous ne saisissez jamais le prix." },
        new { q = "Puis-je être remboursé ?", a = "Seules les commandes payées peuvent être remboursées, à la demande. Un administrateur traite le remboursement ; l'assistant ne peut pas le faire à votre place." },
        new { q = "Mon compte est-il sécurisé ?", a = "Oui : connexion via Keycloak (OIDC/PKCE) avec passkeys/MFA possibles, gérables dans « Sécurité & passkeys »." },
        new { q = "Où voir mes billets et commandes ?", a = "Une fois connecté, dans « Mon espace » (tableau de bord client)." },
        new { q = "Quelle devise ?", a = "Les prix sont en dirhams marocains (MAD)." },
    ];

    private readonly ILlmGateway _llmGateway;
    private readonly ICatalogQueries? _catalog;
    private readonly IAppDbContext? _db;
    private readonly ICurrentUser? _currentUser;

    public AskAssistantHandler(
        ILlmGateway llmGateway,
        ICatalogQueries? catalog = null,
        IAppDbContext? db = null,
        ICurrentUser? currentUser = null)
    {
        ArgumentNullException.ThrowIfNull(llmGateway);

        _llmGateway = llmGateway;
        _catalog = catalog;
        _db = db;
        _currentUser = currentUser;
    }

    public async Task<Result<AssistantAnswerDto>> AskAsync(AskAssistantQuery query, CancellationToken ct = default)
    {
        if (query is null || string.IsNullOrWhiteSpace(query.Message))
        {
            return Result.Fail<AssistantAnswerDto>("ASSISTANT_EMPTY_MESSAGE", "A question is required.");
        }

        var message = query.Message.Trim();
        if (message.Length > MaxMessageChars)
        {
            message = message[..MaxMessageChars];
        }

        var context = await BuildContextAsync(ct).ConfigureAwait(false);

        var llmResult = await _llmGateway
            .AskAsync<AssistantReply>(new LlmRequest(LlmPurposes.AssistantAnswer, message, context), ct)
            .ConfigureAwait(false);

        if (llmResult.Ok && llmResult.Value is not null && !string.IsNullOrWhiteSpace(llmResult.Value.Answer))
        {
            var suggestions = (llmResult.Value.Suggestions ?? [])
                .Where(s => !string.IsNullOrWhiteSpace(s))
                .Select(s => s.Trim())
                .Take(3)
                .ToArray();

            return Result.Ok(new AssistantAnswerDto(llmResult.Value.Answer.Trim(), suggestions, UsedAi: true));
        }

        // Repli gracieux : la passerelle a échoué (quota, circuit ouvert, sortie rejetée).
        return Result.Ok(new AssistantAnswerDto(
            "Désolé, l'assistant est momentanément indisponible. Vous pouvez parcourir les événements, " +
            "consulter vos billets dans « Mon espace », ou réessayer dans un instant.",
            ["Comment fonctionne le billet QR ?", "Quels événements sont à venir ?"],
            UsedAi: false));
    }

    private async Task<object> BuildContextAsync(CancellationToken ct)
    {
        IReadOnlyList<object> upcomingEvents = [];
        if (_catalog is not null)
        {
            var found = await _catalog
                .SearchPublishedEventsAsync(null, 1, MaxEventsInContext, ct)
                .ConfigureAwait(false);

            upcomingEvents = found
                .Select(e => (object)new
                {
                    title = e.Title,
                    startsAt = e.StartsAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture),
                })
                .ToArray();
        }

        object? user = null;
        var userId = _currentUser?.UserId;
        if (!string.IsNullOrWhiteSpace(userId) && _db is not null)
        {
            var rawOrders = await _db.Orders
                .AsNoTracking()
                .Where(o => o.BuyerId == userId)
                .OrderByDescending(o => o.CreatedAt)
                .Take(MaxOrdersInContext)
                .Select(o => new { o.Status, o.AmountCents, o.Currency, o.CreatedAt, o.EventId })
                .ToListAsync(ct)
                .ConfigureAwait(false);

            var eventIds = rawOrders.Select(o => o.EventId).Distinct().ToArray();
            var titles = await _db.Events
                .AsNoTracking()
                .Where(e => eventIds.Contains(e.Id))
                .ToDictionaryAsync(e => e.Id, e => e.Title, ct)
                .ConfigureAwait(false);

            var ticketCount = await _db.Tickets
                .AsNoTracking()
                .Where(t => t.OwnerId == userId)
                .CountAsync(ct)
                .ConfigureAwait(false);

            user = new
            {
                ticketCount,
                orders = rawOrders
                    .Select(o => new
                    {
                        @event = titles.TryGetValue(o.EventId, out var t) ? t : null,
                        status = o.Status.ToString(),
                        amount = FormatMoney(o.AmountCents, o.Currency),
                        date = o.CreatedAt.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                    })
                    .ToArray(),
            };
        }

        return new
        {
            platform = "TicketFlow — billetterie d'événements au Maroc (devise MAD).",
            faq = Faq,
            upcomingEvents,
            user,
        };
    }

    private static string FormatMoney(long cents, string currency) =>
        string.Create(CultureInfo.InvariantCulture, $"{cents / 100m:0.00} {currency}");
}
