namespace TicketFlow.Infrastructure.Ai;

using TicketFlow.Application.Abstractions;
using TicketFlow.Application.Ai;

/// <summary>
/// Circuit breaker states for outbound LLM resilience (DEV-23 / T29 / OWASP LLM10).
/// </summary>
public enum LlmCircuitState
{
    Closed,
    Open,
    HalfOpen
}

/// <summary>
/// Layer 4 zero-dependency resilience policy: per-attempt timeout, bounded transient retry
/// (only 429 / 5xx / network errors), and thread-safe Closed -&gt; Open -&gt; Half-Open circuit breaker.
/// Uses <see cref="IClock"/> for deterministic time control without real sleeps in unit tests.
/// </summary>
public sealed class LlmResiliencePolicy
{
    private readonly LlmGatewayOptions _options;
    private readonly IClock _clock;
    private readonly Func<TimeSpan, CancellationToken, Task> _delayAsync;
    private readonly Lock _gate = new();

    private LlmCircuitState _state = LlmCircuitState.Closed;
    private int _consecutiveFailures;
    private DateTimeOffset _openUntilUtc = DateTimeOffset.MinValue;
    private bool _halfOpenProbeInFlight;

    public LlmResiliencePolicy(
        LlmGatewayOptions options,
        IClock clock,
        Func<TimeSpan, CancellationToken, Task>? delayAsync = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(clock);

        _options = options;
        _clock = clock;
        _delayAsync = delayAsync ?? ((delay, token) => Task.Delay(delay, token));
    }

    public LlmCircuitState CurrentState
    {
        get
        {
            lock (_gate)
            {
                if (_state == LlmCircuitState.Open && _clock.UtcNow >= _openUntilUtc)
                {
                    return LlmCircuitState.HalfOpen;
                }

                return _state;
            }
        }
    }

    public async Task<LlmProviderResponse> ExecuteAsync(
        Func<CancellationToken, Task<LlmProviderResponse>> action,
        CancellationToken ct = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        ct.ThrowIfCancellationRequested();

        var isHalfOpenProbe = false;
        if (!TryEnterCircuit(out isHalfOpenProbe))
        {
            return new LlmProviderResponse(
                Ok: false,
                Content: null,
                StatusCode: null,
                IsTransientFailure: true,
                FailureReason: LlmGatewayErrorCodes.CircuitOpen);
        }

        // In Half-Open state we allow only a single probe attempt (no retries) so a still-broken
        // provider trips straight back to Open immediately.
        var maxAttempts = isHalfOpenProbe ? 1 : Math.Max(1, _options.MaxRetries + 1);
        var attemptTimeout = TimeSpan.FromMilliseconds(Math.Max(100, _options.RequestTimeoutMs));

        LlmProviderResponse lastResponse = new(false, null, null, true, LlmGatewayErrorCodes.ProviderUnavailable);

        try
        {
            for (var attempt = 1; attempt <= maxAttempts; attempt++)
            {
                ct.ThrowIfCancellationRequested();

                using var attemptCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                attemptCts.CancelAfter(attemptTimeout);

                try
                {
                    lastResponse = await action(attemptCts.Token);
                }
                catch (OperationCanceledException) when (ct.IsCancellationRequested)
                {
                    ReleaseHalfOpenProbeIfNeeded(isHalfOpenProbe);
                    throw;
                }
                catch (OperationCanceledException)
                {
                    lastResponse = new LlmProviderResponse(
                        Ok: false,
                        Content: null,
                        StatusCode: null,
                        IsTransientFailure: true,
                        FailureReason: LlmGatewayErrorCodes.ProviderTimeout);
                }
                catch (HttpRequestException)
                {
                    lastResponse = new LlmProviderResponse(
                        Ok: false,
                        Content: null,
                        StatusCode: null,
                        IsTransientFailure: true,
                        FailureReason: LlmGatewayErrorCodes.ProviderUnavailable);
                }

                if (lastResponse.Ok)
                {
                    RecordSuccess();
                    return lastResponse;
                }

                // Only retry explicitly transient failures (429 / 5xx / timeout / network).
                // Permanent client/auth errors (400 / 401 / 403 / 404) never retry.
                if (!lastResponse.IsTransientFailure || attempt == maxAttempts)
                {
                    break;
                }

                var backoffMs = Math.Max(0, _options.RetryBaseDelayMs) * (1 << (attempt - 1));
                if (backoffMs > 0)
                {
                    await _delayAsync(TimeSpan.FromMilliseconds(backoffMs), ct);
                }
            }

            RecordFailure(lastResponse, isHalfOpenProbe);
            return lastResponse;
        }
        catch
        {
            ReleaseHalfOpenProbeIfNeeded(isHalfOpenProbe);
            throw;
        }
    }

    private bool TryEnterCircuit(out bool isHalfOpenProbe)
    {
        lock (_gate)
        {
            isHalfOpenProbe = false;

            if (_state == LlmCircuitState.Closed)
            {
                return true;
            }

            if (_state == LlmCircuitState.Open)
            {
                if (_clock.UtcNow < _openUntilUtc)
                {
                    return false;
                }

                _state = LlmCircuitState.HalfOpen;
                _halfOpenProbeInFlight = true;
                isHalfOpenProbe = true;
                return true;
            }

            // Already HalfOpen: allow only one probe at a time; fail fast for concurrent callers.
            if (_halfOpenProbeInFlight)
            {
                return false;
            }

            _halfOpenProbeInFlight = true;
            isHalfOpenProbe = true;
            return true;
        }
    }

    private void RecordSuccess()
    {
        lock (_gate)
        {
            _consecutiveFailures = 0;
            _state = LlmCircuitState.Closed;
            _halfOpenProbeInFlight = false;
            _openUntilUtc = DateTimeOffset.MinValue;
        }
    }

    private void RecordFailure(LlmProviderResponse response, bool isHalfOpenProbe)
    {
        lock (_gate)
        {
            _halfOpenProbeInFlight = false;

            // 400/404 are caller/request defects and should not trip the global breaker for other users.
            // Transient outages (429/5xx/timeout) and provider auth outages (401/403) DO count toward tripping.
            var countsForBreaker = response.IsTransientFailure || response.StatusCode is 401 or 403;
            if (!countsForBreaker)
            {
                if (isHalfOpenProbe)
                {
                    _state = LlmCircuitState.Closed;
                    _consecutiveFailures = 0;
                }

                return;
            }

            if (isHalfOpenProbe)
            {
                TripOpenLocked();
                return;
            }

            _consecutiveFailures++;
            var threshold = Math.Max(1, _options.CircuitBreakerFailureThreshold);
            if (_consecutiveFailures >= threshold)
            {
                TripOpenLocked();
            }
        }
    }

    private void ReleaseHalfOpenProbeIfNeeded(bool isHalfOpenProbe)
    {
        if (!isHalfOpenProbe)
        {
            return;
        }

        lock (_gate)
        {
            _halfOpenProbeInFlight = false;
        }
    }

    private void TripOpenLocked()
    {
        _state = LlmCircuitState.Open;
        _openUntilUtc = _clock.UtcNow.AddSeconds(Math.Max(1, _options.CircuitBreakerOpenSeconds));
    }
}
