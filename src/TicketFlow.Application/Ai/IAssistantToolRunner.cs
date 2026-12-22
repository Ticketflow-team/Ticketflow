namespace TicketFlow.Application.Ai;

/// <summary>
/// Sanitized, public-only event projection passed to the UC10 Assistant (DEV-25 / T27).
/// Strips internal organizer identifiers and only includes Published events.
/// </summary>
public sealed record AssistantPublicEventView(
    Guid EventId,
    string Title,
    DateTimeOffset StartsAt,
    string Status);

/// <summary>
/// Sanitized, read-only order projection strictly scoped to the signed-in buyer (DEV-25 / T04 / T27).
/// Explicitly strips <c>ClientSecret</c> so payment tokens never enter LLM context.
/// </summary>
public sealed record AssistantOrderView(
    Guid OrderId,
    string Status,
    long AmountCents,
    string Currency,
    DateTimeOffset CreatedAt);

/// <summary>
/// Sanitized, read-only ticket projection strictly scoped to the signed-in owner (DEV-25 / T04 / T27).
/// Never includes <c>RotationSecret</c> or raw QR tokens.
/// </summary>
public sealed record AssistantTicketView(
    Guid TicketId,
    Guid OrderId,
    string Status,
    DateTimeOffset IssuedAt);

/// <summary>
/// Read-only context bundle assembled server-side for the UC10 Assistant (public RAG + user-scoped reads).
/// </summary>
public sealed record AssistantContextBundle(
    IReadOnlyList<PublicFaqSnippet> PublicFaq,
    IReadOnlyList<AssistantPublicEventView> PublicEvents,
    IReadOnlyList<AssistantOrderView> MyOrders,
    IReadOnlyList<AssistantTicketView> MyTickets,
    IReadOnlyList<string> ExecutedTools);

/// <summary>
/// Server-side dispatcher executing strictly READ-ONLY tools bound to the authenticated user's JWT identity
/// (<c>ICurrentUser.UserId</c>), preventing BOLA/IDOR (T04) and Excessive Agency (T28 / OWASP LLM06).
/// </summary>
public interface IAssistantToolRunner
{
    Task<AssistantContextBundle> CollectReadOnlyContextAsync(
        string authenticatedUserId,
        string userMessage,
        CancellationToken ct = default);
}
