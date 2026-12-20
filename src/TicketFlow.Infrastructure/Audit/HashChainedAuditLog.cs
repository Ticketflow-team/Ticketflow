namespace TicketFlow.Infrastructure.Audit;

using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Audit;

/// <summary>
/// Journal d'audit <b>chaîné par hash</b> (DEV-22 / UC8 — menace T09, OWASP A09 Logging &amp; Monitoring Failures).
/// Chaque entrée reprend le <c>Hash</c> de la précédente dans son <c>PrevHash</c> et calcule son propre
/// <c>Hash</c> via <see cref="AuditHash"/> : une altération rétroactive d'une ligne (ou une suppression /
/// réordonnancement) casse le recalcul → détectée par <see cref="VerifyAsync"/>.
/// <para>
/// L'horodatage est tronqué à la microseconde (précision de Postgres <c>timestamptz</c>) pour que le hash
/// recalculé après relecture corresponde au hash stocké. Chaque ajout est persisté immédiatement : on n'audite
/// que des transitions réellement committées.
/// </para>
/// </summary>
public sealed class HashChainedAuditLog : IAuditLog, IAuditChainVerifier
{
    private const long TicksPerMicrosecond = 10; // 1 tick = 100 ns ; 1 µs = 10 ticks

    private static readonly JsonSerializerOptions PayloadOptions = new(JsonSerializerDefaults.Web);

    private readonly IAppDbContext _db;
    private readonly IClock _clock;

    public HashChainedAuditLog(IAppDbContext db, IClock clock)
    {
        ArgumentNullException.ThrowIfNull(db);
        ArgumentNullException.ThrowIfNull(clock);
        _db = db;
        _clock = clock;
    }

    public async Task AppendAsync(
        string actor,
        string action,
        string entityType,
        string entityId,
        object data,
        CancellationToken ct = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(actor);
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityType);
        ArgumentException.ThrowIfNullOrWhiteSpace(entityId);

        var timestamp = TruncateToMicroseconds(_clock.UtcNow);
        var payloadJson = JsonSerializer.Serialize(data, PayloadOptions);

        // Dernier maillon de la chaîne (ou genèse si le journal est vide).
        var lastHash = await _db.AuditLog.AsNoTracking()
            .OrderByDescending(a => a.Seq)
            .Select(a => a.Hash)
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
        var prevHash = string.IsNullOrEmpty(lastHash) ? AuditHash.GenesisPrevHash : lastHash;

        var entry = new AuditEntry
        {
            Timestamp = timestamp,
            Actor = actor,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            PayloadJson = payloadJson,
            PrevHash = prevHash,
            Hash = AuditHash.Compute(prevHash, timestamp, actor, action, entityType, entityId, payloadJson),
        };

        _db.AuditLog.Add(entry);
        await _db.SaveChangesAsync(ct).ConfigureAwait(false);
    }

    public async Task<AuditChainVerification> VerifyAsync(CancellationToken ct = default)
    {
        var entries = await _db.AuditLog.AsNoTracking()
            .OrderBy(a => a.Seq)
            .ToListAsync(ct)
            .ConfigureAwait(false);

        var expectedPrev = AuditHash.GenesisPrevHash;
        long checkedCount = 0;

        foreach (var e in entries)
        {
            if (!string.Equals(e.PrevHash, expectedPrev, StringComparison.Ordinal))
            {
                return new AuditChainVerification(false, checkedCount, e.Seq, "PREV_HASH_MISMATCH");
            }

            var recomputed = AuditHash.Compute(
                e.PrevHash, e.Timestamp, e.Actor, e.Action, e.EntityType, e.EntityId, e.PayloadJson);
            if (!string.Equals(e.Hash, recomputed, StringComparison.Ordinal))
            {
                return new AuditChainVerification(false, checkedCount, e.Seq, "HASH_MISMATCH");
            }

            expectedPrev = e.Hash;
            checkedCount++;
        }

        return new AuditChainVerification(true, checkedCount, null, null);
    }

    private static DateTimeOffset TruncateToMicroseconds(DateTimeOffset value)
    {
        var truncatedTicks = value.Ticks - (value.Ticks % TicksPerMicrosecond);
        return new DateTimeOffset(truncatedTicks, value.Offset);
    }
}
