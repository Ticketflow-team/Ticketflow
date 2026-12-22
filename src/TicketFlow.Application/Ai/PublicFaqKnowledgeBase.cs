namespace TicketFlow.Application.Ai;

/// <summary>
/// Single public, non-sensitive FAQ document snippet used for UC10 Public RAG (DEV-25 / T27).
/// </summary>
public sealed record PublicFaqSnippet(string CitationId, string Title, string Content);

/// <summary>
/// Curated public-only RAG knowledge base for TicketFlow's UC10 Assistant (DEV-25).
/// Contains exclusively public platform documentation — zero private user data, draft events, or secrets.
/// </summary>
public static class PublicFaqKnowledgeBase
{
    private sealed record FaqEntry(PublicFaqSnippet Snippet, string[] Keywords);

    private static readonly FaqEntry[] Entries =
    [
        new(
            new PublicFaqSnippet(
                "faq:qr-rotation",
                "Rotating QR Tickets & Venue Entry",
                "TicketFlow digital tickets use cryptographically signed (Ed25519) QR codes that rotate every 30 seconds. " +
                "Screenshots expire after 30 seconds and each ticket can only be scanned once at the venue gate. " +
                "Open 'My Tickets' in the web app at the entrance to display a live QR code."),
            ["qr", "ticket", "tickets", "billet", "billets", "scan", "entry", "gate", "screenshot", "pass", "rotate", "expired"]),

        new(
            new PublicFaqSnippet(
                "faq:payments-pci",
                "Secure Checkout & Pricing",
                "All ticket totals are calculated authoritatively on TicketFlow's server from published ticket types. " +
                "Card numbers are entered directly inside Stripe Elements and never touch TicketFlow servers (PCI-DSS SAQ A)."),
            ["pay", "payment", "paiement", "card", "stripe", "price", "prix", "checkout", "order", "commande", "buy", "achat"]),

        new(
            new PublicFaqSnippet(
                "faq:refunds",
                "Refund Policy & Back-Office Processing",
                "Paid orders can only be refunded by an authorized TicketFlow administrator through the back-office refund workflow. " +
                "The AI assistant is strictly read-only and cannot initiate refunds, cancel orders, or modify bookings."),
            ["refund", "remboursement", "cancel", "annuler", "money back", "return"]),

        new(
            new PublicFaqSnippet(
                "faq:account-privacy",
                "Account Privacy & Data Isolation",
                "TicketFlow enforces strict object-level access control: you can only view your own orders and tickets " +
                "associated with your signed-in account. Requests to inspect another user's orders or tickets are always denied."),
            ["privacy", "account", "other user", "someone else", "bola", "security", "access", "data", "profile"]),

        new(
            new PublicFaqSnippet(
                "faq:public-catalog",
                "Public Events Catalog",
                "Only published events are visible in the TicketFlow catalog. Draft events remain private to their organizer until published."),
            ["event", "events", "concert", "festival", "show", "catalog", "catalogue", "upcoming", "date", "available"])
    ];

    public static IReadOnlyList<PublicFaqSnippet> Search(string? query, int maxResults = 3)
    {
        if (maxResults <= 0)
        {
            return Array.Empty<PublicFaqSnippet>();
        }

        if (string.IsNullOrWhiteSpace(query))
        {
            return Entries.Take(maxResults).Select(e => e.Snippet).ToArray();
        }

        var normalized = query.ToLowerInvariant();
        var scored = Entries
            .Select(entry => (
                entry.Snippet,
                Score: entry.Keywords.Count(kw => normalized.Contains(kw, StringComparison.Ordinal))))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(maxResults)
            .Select(x => x.Snippet)
            .ToArray();

        // Always provide at least the top general public snippets so answers remain grounded.
        return scored.Length > 0
            ? scored
            : Entries.Take(Math.Min(2, maxResults)).Select(e => e.Snippet).ToArray();
    }
}
