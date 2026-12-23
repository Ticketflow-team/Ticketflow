namespace TicketFlow.Application.Ai;

using System.Globalization;
using System.Text;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Common;

/// <summary>
/// UC10 Assistant handler (DEV-25 / T04 / T26 / T27 / T28 / T29):
/// 1. Validates authenticated actor and message bounds (fail-closed)
/// 2. Collects public-only RAG snippets &amp; JWT-scoped read-only user data via <see cref="IAssistantToolRunner"/>
/// 3. Calls DEV-23 <see cref="ILlmGateway"/> with hardcoded <see cref="LlmPurposes.AssistantAnswer"/>
/// 4. Filters LLM citations strictly against the retrieved context allowlist (prevents citation/URL spoofing)
/// 5. Falls back deterministically to grounded public/user summaries whenever the LLM is unavailable.
/// </summary>
public sealed class AskAssistantHandler : IAssistantService
{
    public const int MaxMessageLength = 1000;

    private readonly IAssistantToolRunner _toolRunner;
    private readonly ILlmGateway? _llmGateway;

    public AskAssistantHandler(IAssistantToolRunner toolRunner, ILlmGateway? llmGateway = null)
    {
        ArgumentNullException.ThrowIfNull(toolRunner);
        _toolRunner = toolRunner;
        _llmGateway = llmGateway;
    }

    public async Task<Result<AssistantReplyDto>> AskAsync(
        AskAssistantCommand command,
        CancellationToken ct = default)
    {
        if (command is null)
        {
            return Result.Fail<AssistantReplyDto>("INVALID_COMMAND", "Assistant request is required.");
        }

        if (string.IsNullOrWhiteSpace(command.AuthenticatedUserId))
        {
            return Result.Fail<AssistantReplyDto>("UNAUTHENTICATED", "An authenticated user identity is required.");
        }

        if (string.IsNullOrWhiteSpace(command.Message))
        {
            return Result.Fail<AssistantReplyDto>("INVALID_MESSAGE", "Message cannot be empty.");
        }

        var trimmedMessage = command.Message.Trim();
        if (trimmedMessage.Length > MaxMessageLength)
        {
            return Result.Fail<AssistantReplyDto>(
                "MESSAGE_TOO_LONG",
                $"Message must not exceed {MaxMessageLength.ToString(CultureInfo.InvariantCulture)} characters.");
        }

        // ── Stage 1: Collect public RAG + strictly JWT-scoped read-only user data (T04 / T27 / T28) ──
        var bundle = await _toolRunner
            .CollectReadOnlyContextAsync(command.AuthenticatedUserId, trimmedMessage, ct)
            .ConfigureAwait(false);

        var allowedCitations = BuildAllowedCitationSet(bundle);

        // ── Stage 2: Call hardened DEV-23 ILlmGateway with hardcoded Purpose ─────────────────────────
        if (_llmGateway is not null)
        {
            var safeContext = new
            {
                publicFaq = bundle.PublicFaq.Select(f => new { id = f.CitationId, title = f.Title, content = f.Content }),
                publishedEvents = bundle.PublicEvents.Select(e => new
                {
                    id = $"event:{e.EventId:D}",
                    title = e.Title,
                    startsAtUtc = e.StartsAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture),
                    status = e.Status
                }),
                signedInUserOrders = bundle.MyOrders.Select(o => new
                {
                    id = $"order:{o.OrderId:D}",
                    status = o.Status,
                    amountCents = o.AmountCents,
                    currency = o.Currency,
                    createdAtUtc = o.CreatedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)
                }),
                signedInUserTickets = bundle.MyTickets.Select(t => new
                {
                    id = $"ticket:{t.TicketId:D}",
                    orderId = t.OrderId.ToString("D"),
                    status = t.Status,
                    issuedAtUtc = t.IssuedAt.UtcDateTime.ToString("O", CultureInfo.InvariantCulture)
                })
            };

            var llmResult = await _llmGateway
                .AskAsync<AssistantLlmAdvice>(
                    new LlmRequest(LlmPurposes.AssistantAnswer, trimmedMessage, safeContext),
                    ct)
                .ConfigureAwait(false);

            if (llmResult.Ok && llmResult.Value is not null)
            {
                // Allowlist filter on citations: prevent hallucinated or injected external URLs/IDs.
                var verifiedCitations = llmResult.Value.Citations
                    .Where(c => !string.IsNullOrWhiteSpace(c) && allowedCitations.Contains(c.Trim()))
                    .Select(c => c.Trim())
                    .Distinct(StringComparer.Ordinal)
                    .ToArray();

                return Result.Ok(new AssistantReplyDto(
                    Answer: llmResult.Value.Answer.Trim(),
                    Citations: verifiedCitations,
                    ExecutedTools: bundle.ExecutedTools,
                    UsedAi: true));
            }
        }

        // ── Stage 3: Fail-closed deterministic grounded fallback (T29 / OWASP LLM10) ────────────────
        var fallbackAnswer = BuildDeterministicFallback(bundle);
        var fallbackCitations = bundle.PublicFaq.Select(f => f.CitationId).Take(3).ToArray();

        return Result.Ok(new AssistantReplyDto(
            Answer: fallbackAnswer,
            Citations: fallbackCitations,
            ExecutedTools: bundle.ExecutedTools,
            UsedAi: false));
    }

    private static HashSet<string> BuildAllowedCitationSet(AssistantContextBundle bundle)
    {
        var set = new HashSet<string>(StringComparer.Ordinal);
        foreach (var faq in bundle.PublicFaq)
        {
            set.Add(faq.CitationId);
        }

        foreach (var ev in bundle.PublicEvents)
        {
            set.Add($"event:{ev.EventId:D}");
        }

        foreach (var order in bundle.MyOrders)
        {
            set.Add($"order:{order.OrderId:D}");
        }

        foreach (var ticket in bundle.MyTickets)
        {
            set.Add($"ticket:{ticket.TicketId:D}");
        }

        return set;
    }

    private static string BuildDeterministicFallback(AssistantContextBundle bundle)
    {
        var sb = new StringBuilder();
        sb.Append("The AI assistant is temporarily unavailable. Here is verified information from TicketFlow:");

        foreach (var faq in bundle.PublicFaq)
        {
            sb.Append(' ').Append(faq.Title).Append(": ").Append(faq.Content);
        }

        if (bundle.PublicEvents.Count > 0)
        {
            var titles = string.Join(", ", bundle.PublicEvents.Take(3).Select(e => e.Title));
            sb.Append(" Published events available: ").Append(titles).Append('.');
        }

        if (bundle.ExecutedTools.Contains("my_orders_read", StringComparer.Ordinal))
        {
            sb.Append(" You currently have ")
                .Append(bundle.MyOrders.Count.ToString(CultureInfo.InvariantCulture))
                .Append(" order(s) on your account.");
        }

        if (bundle.ExecutedTools.Contains("my_tickets_read", StringComparer.Ordinal))
        {
            sb.Append(" You currently have ")
                .Append(bundle.MyTickets.Count.ToString(CultureInfo.InvariantCulture))
                .Append(" ticket(s) on your account.");
        }

        return sb.ToString();
    }
}
