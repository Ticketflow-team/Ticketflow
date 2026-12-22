namespace TicketFlow.Domain.Fraud;

using System.Security.Cryptography;
using System.Text;

/// <summary>
/// Sliding-window entity-relationship graph analyzer for catching multi-account scalping
/// and collusion rings (DEV-24 / UC9 / T06).
/// Tracks anonymized edges (Account &lt;-&gt; IP / Device / Payment fingerprint hashes) and runs
/// a bounded BFS traversal to detect multi-hop clusters without requiring an external graph DB.
/// </summary>
public sealed class FraudGraphAnalyzer
{
    public const int DefaultMaxRecords = 10_000;
    public const int MaxBfsVisitedAccounts = 64;

    private readonly Lock _gate = new();
    private readonly LinkedList<GraphObservation> _observations = new();
    private readonly int _maxRecords;

    public FraudGraphAnalyzer(int maxRecords = DefaultMaxRecords)
    {
        if (maxRecords <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(maxRecords), "Max records must be positive.");
        }

        _maxRecords = maxRecords;
    }

    /// <summary>
    /// Deterministically hashes a raw identifier (userId, IP, device token, card fingerprint)
    /// into a short, non-reversible anonymized graph node identifier (T27 data minimization).
    /// </summary>
    public static string PseudonymizeNode(string prefix, string? rawValue)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(prefix);
        if (string.IsNullOrWhiteSpace(rawValue))
        {
            return string.Empty;
        }

        var normalized = $"{prefix}:{rawValue.Trim()}";
        var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(normalized));
        var hex = Convert.ToHexStringLower(hashBytes.AsSpan(0, 8));
        return $"{prefix}:{hex}";
    }

    /// <summary>
    /// Records the anonymized account/resource edges for the current order, evicts expired
    /// observations outside <paramref name="window"/>, and computes direct hub degrees plus
    /// the bounded multi-hop BFS connected account cluster size.
    /// </summary>
    public FraudGraphMetrics RecordAndAnalyze(
        string accountHash,
        string? ipHash,
        string? deviceHash,
        string? paymentHash,
        DateTimeOffset observedAtUtc,
        TimeSpan window)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(accountHash);
        if (window <= TimeSpan.Zero)
        {
            throw new ArgumentOutOfRangeException(nameof(window), "Window must be positive.");
        }

        var normalizedIp = NormalizeOptional(ipHash);
        var normalizedDevice = NormalizeOptional(deviceHash);
        var normalizedPayment = NormalizeOptional(paymentHash);

        lock (_gate)
        {
            var cutoff = observedAtUtc - window;
            while (_observations.First is not null && _observations.First.Value.ObservedAtUtc < cutoff)
            {
                _observations.RemoveFirst();
            }

            _observations.AddLast(new GraphObservation(
                accountHash,
                normalizedIp,
                normalizedDevice,
                normalizedPayment,
                observedAtUtc));

            while (_observations.Count > _maxRecords)
            {
                _observations.RemoveFirst();
            }

            return ComputeMetricsLocked(accountHash, normalizedIp, normalizedDevice, normalizedPayment);
        }
    }

    private FraudGraphMetrics ComputeMetricsLocked(
        string targetAccount,
        string? targetIp,
        string? targetDevice,
        string? targetPayment)
    {
        var ipToAccounts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var deviceToAccounts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var paymentToAccounts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var accountToResources = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);
        var resourceToAccounts = new Dictionary<string, HashSet<string>>(StringComparer.Ordinal);

        foreach (var obs in _observations)
        {
            if (obs.IpHash is not null)
            {
                AddEdge(ipToAccounts, obs.IpHash, obs.AccountHash);
                AddBipartiteEdge(accountToResources, resourceToAccounts, obs.AccountHash, $"ip|{obs.IpHash}");
            }

            if (obs.DeviceHash is not null)
            {
                AddEdge(deviceToAccounts, obs.DeviceHash, obs.AccountHash);
                AddBipartiteEdge(accountToResources, resourceToAccounts, obs.AccountHash, $"dev|{obs.DeviceHash}");
            }

            if (obs.PaymentHash is not null)
            {
                AddEdge(paymentToAccounts, obs.PaymentHash, obs.AccountHash);
                AddBipartiteEdge(accountToResources, resourceToAccounts, obs.AccountHash, $"pay|{obs.PaymentHash}");
            }
        }

        var sameIpCount = targetIp is not null && ipToAccounts.TryGetValue(targetIp, out var ipAccounts)
            ? ipAccounts.Count
            : 0;
        var sameDeviceCount = targetDevice is not null && deviceToAccounts.TryGetValue(targetDevice, out var devAccounts)
            ? devAccounts.Count
            : 0;
        var samePaymentCount = targetPayment is not null && paymentToAccounts.TryGetValue(targetPayment, out var payAccounts)
            ? payAccounts.Count
            : 0;

        var clusterSize = ComputeBoundedBfsClusterSize(targetAccount, accountToResources, resourceToAccounts);

        return new FraudGraphMetrics(
            LinkedAccountsOnSameIp: sameIpCount,
            LinkedAccountsOnSameDevice: sameDeviceCount,
            LinkedAccountsOnSamePayment: samePaymentCount,
            ConnectedClusterSize: clusterSize);
    }

    private static int ComputeBoundedBfsClusterSize(
        string startAccount,
        Dictionary<string, HashSet<string>> accountToResources,
        Dictionary<string, HashSet<string>> resourceToAccounts)
    {
        var visitedAccounts = new HashSet<string>(StringComparer.Ordinal) { startAccount };
        var visitedResources = new HashSet<string>(StringComparer.Ordinal);
        var queue = new Queue<string>();
        queue.Enqueue(startAccount);

        while (queue.Count > 0 && visitedAccounts.Count < MaxBfsVisitedAccounts)
        {
            var currentAccount = queue.Dequeue();
            if (!accountToResources.TryGetValue(currentAccount, out var resources))
            {
                continue;
            }

            foreach (var resource in resources)
            {
                if (!visitedResources.Add(resource))
                {
                    continue;
                }

                if (!resourceToAccounts.TryGetValue(resource, out var linkedAccounts))
                {
                    continue;
                }

                foreach (var linkedAccount in linkedAccounts)
                {
                    if (visitedAccounts.Add(linkedAccount))
                    {
                        queue.Enqueue(linkedAccount);
                        if (visitedAccounts.Count >= MaxBfsVisitedAccounts)
                        {
                            return visitedAccounts.Count;
                        }
                    }
                }
            }
        }

        return visitedAccounts.Count;
    }

    private static void AddEdge(Dictionary<string, HashSet<string>> map, string key, string value)
    {
        if (!map.TryGetValue(key, out var set))
        {
            set = new HashSet<string>(StringComparer.Ordinal);
            map[key] = set;
        }

        set.Add(value);
    }

    private static void AddBipartiteEdge(
        Dictionary<string, HashSet<string>> accountToResources,
        Dictionary<string, HashSet<string>> resourceToAccounts,
        string account,
        string resource)
    {
        AddEdge(accountToResources, account, resource);
        AddEdge(resourceToAccounts, resource, account);
    }

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private sealed record GraphObservation(
        string AccountHash,
        string? IpHash,
        string? DeviceHash,
        string? PaymentHash,
        DateTimeOffset ObservedAtUtc);
}
