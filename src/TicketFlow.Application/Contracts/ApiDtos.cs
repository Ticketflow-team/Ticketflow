namespace TicketFlow.Application.Contracts;

// ── Catalogue (UC2, UC7) ───────────────────────────────────────────────────────
public sealed record TicketTypeDto(
    Guid Id,
    string Name,
    long PriceCents,
    string Currency,
    int AvailableQuantity);

public sealed record EventSummaryDto(
    Guid Id,
    string Title,
    DateTimeOffset StartsAt,
    string Status);

public sealed record EventDto(
    Guid Id,
    string OrganizerId,
    string Title,
    DateTimeOffset StartsAt,
    string Status,
    IReadOnlyList<TicketTypeDto> TicketTypes);

public sealed record CreateEventDto(
    string Title,
    DateTimeOffset StartsAt);

public sealed record UpdateEventDto(
    string Title,
    DateTimeOffset StartsAt);

// ── Commandes & Paiement (UC3, UC4 — T01/T02 : AUCUN champ montant en entrée) ──
public sealed record OrderLineDto(Guid TicketTypeId, int Quantity);

public sealed record CreateOrderDto(
    Guid EventId,
    IReadOnlyList<OrderLineDto> Items);

public sealed record OrderDto(
    Guid Id,
    string Status,
    long AmountCents,
    string Currency,
    string? ClientSecret,
    DateTimeOffset CreatedAt);

// ── Billets & Contrôle (UC5, UC6 — T25) ────────────────────────────────────────
public sealed record TicketDto(
    Guid Id,
    Guid OrderId,
    string Status,
    DateTimeOffset IssuedAt);

public sealed record QrTokenDto(
    string Token,
    int ExpiresInSeconds);

public sealed record ValidateTicketDto(string Token);

public sealed record TicketValidationResultDto(
    bool Valid,
    string Reason);

// ── IA & Fraude (UC9–UC12) ─────────────────────────────────────────────────────
public sealed record AiAssistantRequestDto(string Message);

public sealed record AiAssistantResponseDto(string Answer);

public sealed record FraudScoreDto(
    Guid OrderId,
    int Score,
    string Decision,
    string Explanation);

// ── Back-Office, Audit & Identité (UC1, UC8) ───────────────────────────────────
public sealed record RefundRequestDto(string Reason);

public sealed record RefundResultDto(
    Guid OrderId,
    string Status,
    string RefundId,
    long AmountCents,
    string Currency);

public sealed record AuditDto(
    long Seq,
    DateTimeOffset Timestamp,
    string Actor,
    string Action,
    string EntityType,
    string EntityId,
    string Hash);

public sealed record ProfileDto(
    string UserId,
    IReadOnlyList<string> Roles);

// ── Profil client détaillé (« Mon compte ») ────────────────────────────────────
public sealed record ProfileDetailsDto(
    string UserId,
    string DisplayName,
    string? Phone,
    string? City,
    string? Country,
    string PreferredLanguage,
    bool MarketingEmailsOptIn,
    DateTimeOffset CreatedAt,
    DateTimeOffset UpdatedAt);

public sealed record UpdateProfileDto(
    string DisplayName,
    string? Phone,
    string? City,
    string? Country,
    string PreferredLanguage,
    bool MarketingEmailsOptIn);
