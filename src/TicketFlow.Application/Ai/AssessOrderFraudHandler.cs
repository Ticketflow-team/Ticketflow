namespace TicketFlow.Application.Ai;

using System.Globalization;
using System.Text;
using Microsoft.EntityFrameworkCore;
using TicketFlow.Application.Abstractions;
using TicketFlow.Domain.Common;
using TicketFlow.Domain.Fraud;

/// <summary>
/// UC9 Anti-Fraud handler (DEV-24 / T06 / T26 / T27 / T28 / T29):
/// 1. Pseudonymizes all account/network/device/payment identifiers (T27)
/// 2. Computes multi-hop collusion metrics via <see cref="IFraudSignalGraph"/>
/// 3. Locks authoritative Score (0..100) and Decision via <see cref="DeterministicFraudRuleEngine"/>
/// 4. Optionally requests a human-readable narrative via <see cref="ILlmGateway"/> (<c>fraud-explanation</c>)
///    — LLM output can NEVER alter Score or Decision; failures fall back to deterministic explanation (T26/T28/T29)
/// 5. Persists <see cref="FraudScore"/> and appends a hash-chained audit entry when configured (T08).
/// </summary>
public sealed class AssessOrderFraudHandler : IFraudAssessmentService
{
    private readonly IFraudSignalGraph _graph;
    private readonly IClock _clock;
    private readonly ILlmGateway? _llmGateway;
    private readonly IAppDbContext? _db;
    private readonly IAuditLog? _auditLog;
    private readonly ICurrentUser? _currentUser;

    public AssessOrderFraudHandler(
        IFraudSignalGraph graph,
        IClock clock,
        ILlmGateway? llmGateway = null,
        IAppDbContext? db = null,
        IAuditLog? auditLog = null,
        ICurrentUser? currentUser = null)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(clock);

        _graph = graph;
        _clock = clock;
        _llmGateway = llmGateway;
        _db = db;
        _auditLog = auditLog;
        _currentUser = currentUser;
    }

    public async Task<Result<FraudAssessmentDto>> AssessAsync(
        AssessOrderFraudCommand command,
        CancellationToken ct = default)
    {
        if (command is null)
        {
            return Result.Fail<FraudAssessmentDto>("INVALID_COMMAND", "Fraud assessment command is required.");
        }

        if (command.OrderId == Guid.Empty)
        {
            return Result.Fail<FraudAssessmentDto>("INVALID_ORDER_ID", "OrderId must not be empty.");
        }

        if (string.IsNullOrWhiteSpace(command.BuyerId))
        {
            return Result.Fail<FraudAssessmentDto>("INVALID_BUYER_ID", "BuyerId is required.");
        }

        if (command.TicketQuantity <= 0)
        {
            return Result.Fail<FraudAssessmentDto>("INVALID_QUANTITY", "TicketQuantity must be positive.");
        }

        if (command.AmountCents < 0)
        {
            return Result.Fail<FraudAssessmentDto>("INVALID_AMOUNT", "AmountCents cannot be negative.");
        }

        // ── Stage 1: Pseudonymize identifiers & run sliding-window collusion graph (T27) ──
        var accountHash = FraudGraphAnalyzer.PseudonymizeNode("acct", command.BuyerId);
        var ipHash = string.IsNullOrWhiteSpace(command.RawIpAddress)
            ? null
            : FraudGraphAnalyzer.PseudonymizeNode("ip", command.RawIpAddress);
        var deviceHash = string.IsNullOrWhiteSpace(command.RawDeviceFingerprint)
            ? null
            : FraudGraphAnalyzer.PseudonymizeNode("dev", command.RawDeviceFingerprint);
        var paymentHash = string.IsNullOrWhiteSpace(command.RawPaymentFingerprint)
            ? null
            : FraudGraphAnalyzer.PseudonymizeNode("pay", command.RawPaymentFingerprint);

        var graphMetrics = _graph.RecordAndAnalyze(
            accountHash,
            ipHash,
            deviceHash,
            paymentHash,
            _clock.UtcNow);

        // ── Stage 2: Deterministic weighted rules lock Score & Decision (THE BOSS) ────────
        var signals = new FraudOrderSignals(
            OrderId: command.OrderId,
            BuyerAccountHash: accountHash,
            TicketQuantity: command.TicketQuantity,
            AmountCents: command.AmountCents,
            OrdersInLastMinute: Math.Max(0, command.OrdersInLastMinute),
            AccountAgeMinutes: Math.Max(0, command.AccountAgeMinutes),
            IpRiskIndex: Math.Clamp(command.IpRiskIndex, 0.0, 1.0),
            IpHash: ipHash,
            DeviceFingerprintHash: deviceHash,
            PaymentFingerprintHash: paymentHash);

        var evaluation = DeterministicFraudRuleEngine.Evaluate(signals, graphMetrics);
        var triggeredRuleCodes = evaluation.TriggeredRules.Select(r => r.RuleCode).ToArray();

        // ── Stage 3: Advisory LLM explanation ONLY (cannot alter Score or Decision) ───────
        var explanation = evaluation.DeterministicExplanation;
        var usedAiExplanation = false;

        if (_llmGateway is not null)
        {
            var safeContext = new
            {
                lockedScore = evaluation.Score,
                lockedDecision = evaluation.Decision.ToCanonicalString(),
                ticketQuantity = signals.TicketQuantity,
                ordersInLastMinute = signals.OrdersInLastMinute,
                accountAgeMinutes = signals.AccountAgeMinutes,
                ipRiskIndex = Math.Round(signals.IpRiskIndex, 2),
                triggeredRules = triggeredRuleCodes,
                graphMetrics = new
                {
                    linkedAccountsOnSameIp = graphMetrics.LinkedAccountsOnSameIp,
                    linkedAccountsOnSameDevice = graphMetrics.LinkedAccountsOnSameDevice,
                    linkedAccountsOnSamePayment = graphMetrics.LinkedAccountsOnSamePayment,
                    connectedClusterSize = graphMetrics.ConnectedClusterSize
                }
            };

            var userText = string.IsNullOrWhiteSpace(command.BehaviorNote)
                ? "Explain the locked anti-fraud assessment from the structured context."
                : command.BehaviorNote;

            var llmResult = await _llmGateway
                .AskAsync<FraudExplanationAdvice>(
                    new LlmRequest(LlmPurposes.FraudExplanation, userText, safeContext),
                    ct)
                .ConfigureAwait(false);

            if (llmResult.Ok && llmResult.Value is not null)
            {
                explanation = FormatAiExplanation(evaluation, llmResult.Value);
                usedAiExplanation = true;
            }
            else if (!string.IsNullOrWhiteSpace(llmResult.RawExplanation))
            {
                explanation = $"{evaluation.DeterministicExplanation} (AI narrative unavailable: {llmResult.RawExplanation})";
            }
        }

        // ── Stage 4: Materialize locked FraudScore entity, persist & audit ────────────────
        var entity = evaluation.ToEntity(explanation);

        if (command.PersistResult && _db is not null)
        {
            var existing = await _db.FraudScores
                .FirstOrDefaultAsync(f => f.OrderId == command.OrderId, ct)
                .ConfigureAwait(false);

            if (existing is null)
            {
                _db.FraudScores.Add(entity);
            }
            else
            {
                existing.Score = entity.Score;
                existing.Decision = entity.Decision;
                existing.Explanation = entity.Explanation;
            }

            await _db.SaveChangesAsync(ct).ConfigureAwait(false);

            if (_auditLog is not null)
            {
                var actor = string.IsNullOrWhiteSpace(_currentUser?.UserId) ? "system:anti-fraud" : _currentUser.UserId!;
                await _auditLog.AppendAsync(
                    actor: actor,
                    action: "FRAUD_ASSESSED",
                    entityType: "Order",
                    entityId: command.OrderId.ToString("D", CultureInfo.InvariantCulture),
                    data: new
                    {
                        score = entity.Score,
                        decision = entity.Decision,
                        triggeredRules = triggeredRuleCodes,
                        usedAiExplanation
                    },
                    ct: ct).ConfigureAwait(false);
            }
        }

        return Result.Ok(new FraudAssessmentDto(
            OrderId: entity.OrderId,
            Score: entity.Score,
            Decision: entity.Decision,
            Explanation: entity.Explanation,
            UsedAiExplanation: usedAiExplanation,
            TriggeredRules: triggeredRuleCodes,
            GraphMetrics: graphMetrics));
    }

    public async Task<FraudScoreSummaryDto?> GetScoreAsync(Guid orderId, CancellationToken ct = default)
    {
        if (orderId == Guid.Empty || _db is null)
        {
            return null;
        }

        return await _db.FraudScores
            .AsNoTracking()
            .Where(f => f.OrderId == orderId)
            .Select(f => new FraudScoreSummaryDto(f.OrderId, f.Score, f.Decision, f.Explanation))
            .FirstOrDefaultAsync(ct)
            .ConfigureAwait(false);
    }

    private static string FormatAiExplanation(FraudEvaluationResult evaluation, FraudExplanationAdvice advice)
    {
        var sb = new StringBuilder();
        sb.Append('[').Append(evaluation.Decision.ToCanonicalString())
            .Append(" | ").Append(evaluation.Score.ToString(CultureInfo.InvariantCulture))
            .Append("/100] ")
            .Append(advice.Summary.Trim());

        if (advice.KeyRiskFactors is { Count: > 0 })
        {
            var factors = string.Join("; ", advice.KeyRiskFactors.Where(f => !string.IsNullOrWhiteSpace(f)).Select(f => f.Trim()));
            if (!string.IsNullOrEmpty(factors))
            {
                sb.Append(" Factors: ").Append(factors).Append('.');
            }
        }

        if (!string.IsNullOrWhiteSpace(advice.RecommendedActionNote))
        {
            sb.Append(" Note: ").Append(advice.RecommendedActionNote.Trim());
        }

        return sb.ToString();
    }
}
