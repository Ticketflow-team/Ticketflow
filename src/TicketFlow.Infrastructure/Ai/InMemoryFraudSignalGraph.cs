namespace TicketFlow.Infrastructure.Ai;

using TicketFlow.Application.Ai;
using TicketFlow.Domain.Fraud;

/// <summary>
/// Thread-safe, sliding-window in-memory implementation of <see cref="IFraudSignalGraph"/> (DEV-24 / UC9).
/// Backed by <see cref="FraudGraphAnalyzer"/> with zero external dependencies and deterministic clock support.
/// </summary>
public sealed class InMemoryFraudSignalGraph : IFraudSignalGraph
{
    public static readonly TimeSpan DefaultWindow = TimeSpan.FromHours(24);

    private readonly FraudGraphAnalyzer _analyzer;
    private readonly TimeSpan _window;

    public InMemoryFraudSignalGraph(TimeSpan? window = null, int maxRecords = FraudGraphAnalyzer.DefaultMaxRecords)
    {
        _window = window ?? DefaultWindow;
        if (_window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window), "Sliding window must be positive.");
        }

        _analyzer = new FraudGraphAnalyzer(maxRecords);
    }

    public FraudGraphMetrics RecordAndAnalyze(
        string buyerAccountHash,
        string? ipHash,
        string? deviceFingerprintHash,
        string? paymentFingerprintHash,
        DateTimeOffset observedAtUtc)
    {
        return _analyzer.RecordAndAnalyze(
            buyerAccountHash,
            ipHash,
            deviceFingerprintHash,
            paymentFingerprintHash,
            observedAtUtc,
            _window);
    }
}
