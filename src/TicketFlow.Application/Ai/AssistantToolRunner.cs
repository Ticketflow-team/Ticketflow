namespace TicketFlow.Application.Ai;

using TicketFlow.Application.Catalog;
using TicketFlow.Application.Ordering;
using TicketFlow.Application.Ticketing;

/// <summary>
/// Deterministic server-side read-only tool &amp; Public RAG collector for UC10 Assistant (DEV-25).
/// Security invariants:
/// - Public RAG queries ONLY Published events via <see cref="ICatalogQueries"/> (never Draft events).
/// - User-scoped tools (<see cref="IOrderQueries"/>, <see cref="ITicketQueries"/>) ALWAYS bind
///   <paramref name="authenticatedUserId"/> from the verified JWT (<c>ICurrentUser.UserId</c>),
///   never any user ID mentioned in the prompt text (anti-BOLA T04).
/// - Strips sensitive fields (<c>ClientSecret</c>, <c>OrganizerId</c>, <c>RotationSecret</c>) before context assembly (T27).
/// - Exposes ZERO write tools (anti-Excessive Agency T28 / OWASP LLM06).
/// </summary>
public sealed class AssistantToolRunner : IAssistantToolRunner
{
    public const int MaxEventsReturned = 5;
    public const int MaxUserRecordsReturned = 10;

    private static readonly string[] OrderKeywords =
        ["order", "orders", "commande", "commandes", "purchase", "achat", "paid", "pending", "refund", "remboursement", "receipt", "my ", "mes ", "mon "];

    private static readonly string[] TicketKeywords =
        ["ticket", "tickets", "billet", "billets", "qr", "pass", "scan", "entry", "seat", "my ", "mes ", "mon "];

    private static readonly string[] CatalogKeywords =
        ["event", "events", "concert", "festival", "show", "spectacle", "catalog", "catalogue", "upcoming", "available", "when", "what", "list", "find", "search"];

    private readonly ICatalogQueries? _catalogQueries;
    private readonly IOrderQueries? _orderQueries;
    private readonly ITicketQueries? _ticketQueries;

    public AssistantToolRunner(
        ICatalogQueries? catalogQueries = null,
        IOrderQueries? orderQueries = null,
        ITicketQueries? ticketQueries = null)
    {
        _catalogQueries = catalogQueries;
        _orderQueries = orderQueries;
        _ticketQueries = ticketQueries;
    }

    public async Task<AssistantContextBundle> CollectReadOnlyContextAsync(
        string authenticatedUserId,
        string userMessage,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(authenticatedUserId);

        var message = userMessage ?? string.Empty;
        var normalized = message.ToLowerInvariant();
        var executedTools = new List<string>();

        // 1. Public FAQ RAG (always safe, public documentation only).
        var faq = PublicFaqKnowledgeBase.Search(message, maxResults: 3);
        executedTools.Add("public_faq_rag");

        // 2. Public Events Catalog (Published events ONLY via ICatalogQueries).
        IReadOnlyList<AssistantPublicEventView> publicEvents = Array.Empty<AssistantPublicEventView>();
        if (_catalogQueries is not null && (MatchesAny(normalized, CatalogKeywords) || string.IsNullOrWhiteSpace(normalized)))
        {
            var rawEvents = await _catalogQueries
                .SearchPublishedEventsAsync(query: null, page: 1, pageSize: MaxEventsReturned, ct)
                .ConfigureAwait(false);

            publicEvents = rawEvents
                .Where(e => string.Equals(e.Status, "Published", StringComparison.OrdinalIgnoreCase))
                .Take(MaxEventsReturned)
                .Select(e => new AssistantPublicEventView(e.Id, e.Title, e.StartsAt, e.Status))
                .ToArray();

            executedTools.Add("public_catalog_search");
        }

        // 3. Authenticated user's OWN orders (read-only, JWT userId bound, ClientSecret stripped).
        IReadOnlyList<AssistantOrderView> myOrders = Array.Empty<AssistantOrderView>();
        if (_orderQueries is not null && MatchesAny(normalized, OrderKeywords))
        {
            var rawOrders = await _orderQueries
                .GetMyOrdersAsync(authenticatedUserId, ct)
                .ConfigureAwait(false);

            myOrders = rawOrders
                .Take(MaxUserRecordsReturned)
                .Select(o => new AssistantOrderView(o.Id, o.Status, o.AmountCents, o.Currency, o.CreatedAt))
                .ToArray();

            executedTools.Add("my_orders_read");
        }

        // 4. Authenticated user's OWN tickets (read-only, JWT userId bound, RotationSecret never loaded).
        IReadOnlyList<AssistantTicketView> myTickets = Array.Empty<AssistantTicketView>();
        if (_ticketQueries is not null && MatchesAny(normalized, TicketKeywords))
        {
            var rawTickets = await _ticketQueries
                .GetMyTicketsAsync(authenticatedUserId, ct)
                .ConfigureAwait(false);

            myTickets = rawTickets
                .Take(MaxUserRecordsReturned)
                .Select(t => new AssistantTicketView(t.Id, t.OrderId, t.Status, t.IssuedAt))
                .ToArray();

            executedTools.Add("my_tickets_read");
        }

        return new AssistantContextBundle(
            PublicFaq: faq,
            PublicEvents: publicEvents,
            MyOrders: myOrders,
            MyTickets: myTickets,
            ExecutedTools: executedTools);
    }

    private static bool MatchesAny(string normalizedMessage, string[] keywords)
    {
        foreach (var keyword in keywords)
        {
            if (normalizedMessage.Contains(keyword, StringComparison.Ordinal))
            {
                return true;
            }
        }

        return false;
    }
}
