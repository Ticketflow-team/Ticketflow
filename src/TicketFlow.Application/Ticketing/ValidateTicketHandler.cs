namespace TicketFlow.Application.Ticketing;

using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Contracts;
using TicketFlow.Domain.Ticketing;

/// <summary>
/// Fail-closed QR ticket validation handler for venue controllers (UC6 / DEV-20 / T25).
///
/// Validation sequence (strict order):
/// <list type="number">
///   <item>Verify Ed25519 signature &amp; header allowlist (<c>alg=Ed25519</c>, known <c>kid</c>).</item>
///   <item>Load ticket by verified <c>tid</c>.</item>
///   <item>Verify per-ticket HMAC-SHA256 rotation proof in constant time.</item>
///   <item>Reject expired 30 s rotation windows (anti-screenshot / anti-replay).</item>
///   <item>Atomically mark ticket <see cref="TicketStatus.Used"/> (anti-double-scan) and log <see cref="TicketScan"/>.</item>
/// </list>
/// </summary>
public sealed class ValidateTicketHandler : IValidateTicketHandler
{
    private readonly IAppDbContext _db;
    private readonly IRotatingTicketTokenService _tokenService;
    private readonly IClock _clock;
    private readonly IAuditLog? _auditLog;

    public ValidateTicketHandler(
        IAppDbContext db,
        IRotatingTicketTokenService tokenService,
        IClock clock,
        IAuditLog? auditLog = null)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(tokenService);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _tokenService = tokenService;
        _clock = clock;
        _auditLog = auditLog;
    }

    public async Task<TicketValidationResultDto> HandleAsync(
        string token,
        string controllerId,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(controllerId))
        {
            return new TicketValidationResultDto(false, "INVALID_CONTROLLER");
        }

        var now = _clock.UtcNow;

        // 1. Vérification cryptographique Ed25519 + allowlist d'en-tête (fail-closed).
        var verification = _tokenService.VerifyToken(token, now);
        if (!verification.SignatureValid || verification.TicketId is null)
        {
            return new TicketValidationResultDto(false, verification.Reason);
        }

        // 2. Chargement du billet (identifiant extrait d'un payload authentifié).
        var ticket = await _db.Tickets
            .FirstOrDefaultAsync(t => t.Id == verification.TicketId.Value, ct)
            .ConfigureAwait(false);
        if (ticket is null)
        {
            return new TicketValidationResultDto(false, "TICKET_NOT_FOUND");
        }

        // 3. Vérification en temps constant de la preuve HMAC liée au secret par billet.
        if (!_tokenService.VerifyRotationProof(verification, ticket.RotationSecret))
        {
            await RecordScanAsync(ticket.Id, controllerId, now, ScanResult.InvalidSignature, ct)
                .ConfigureAwait(false);
            return new TicketValidationResultDto(false, "INVALID_ROTATION_PROOF");
        }

        // 4. Fenêtre rotative 30 s expirée (anti-capture d'écran / anti-rejeu T25).
        if (verification.Expired)
        {
            await RecordScanAsync(ticket.Id, controllerId, now, ScanResult.Expired, ct)
                .ConfigureAwait(false);
            return new TicketValidationResultDto(false, "TICKET_QR_EXPIRED");
        }

        // 5. Consommation unique côté domaine (anti double-scan T25).
        var markResult = ticket.MarkUsed();
        if (markResult.IsFailure)
        {
            var scanResult = ticket.Status == TicketStatus.Used
                ? ScanResult.AlreadyScanned
                : ScanResult.InvalidSignature;
            await RecordScanAsync(ticket.Id, controllerId, now, scanResult, ct)
                .ConfigureAwait(false);
            return new TicketValidationResultDto(false, markResult.ErrorCode ?? "TICKET_INVALID");
        }

        await RecordScanAsync(ticket.Id, controllerId, now, ScanResult.Valid, ct)
            .ConfigureAwait(false);

        if (_auditLog is not null)
        {
            await _auditLog.AppendAsync(
                actor: controllerId,
                action: "TICKET_VALIDATED",
                entityType: nameof(Ticket),
                entityId: ticket.Id.ToString("D"),
                data: new { ticket.OrderId, ScannedAt = now },
                ct).ConfigureAwait(false);
        }

        return new TicketValidationResultDto(true, "VALID");
    }

    private async Task RecordScanAsync(
        Guid ticketId,
        string controllerId,
        DateTimeOffset scannedAt,
        ScanResult result,
        CancellationToken ct)
    {
        _db.TicketScans.Add(new TicketScan
        {
            TicketId = ticketId,
            ControllerId = controllerId,
            ScannedAt = scannedAt,
            Result = result,
        });

        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }
}
