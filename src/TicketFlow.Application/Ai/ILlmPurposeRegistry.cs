namespace TicketFlow.Application.Ai;

using System.Collections.Frozen;

/// <summary>
/// Allowlist registry mapping approved purpose names to their server-side policies (DEV-23 / T28).
/// Any purpose not present in this registry is rejected fail-closed.
/// </summary>
public interface ILlmPurposeRegistry
{
    bool TryGetPolicy(string purpose, out LlmPurposePolicy? policy);

    IReadOnlyCollection<string> RegisteredPurposes { get; }
}

/// <summary>
/// Immutable, case-sensitive allowlist registry of LLM purpose policies.
/// </summary>
public sealed class InMemoryLlmPurposeRegistry : ILlmPurposeRegistry
{
    private readonly FrozenDictionary<string, LlmPurposePolicy> _policies;

    public InMemoryLlmPurposeRegistry(IEnumerable<LlmPurposePolicy> policies)
    {
        ArgumentNullException.ThrowIfNull(policies);

        var map = new Dictionary<string, LlmPurposePolicy>(StringComparer.Ordinal);
        foreach (var policy in policies)
        {
            ArgumentNullException.ThrowIfNull(policy);

            if (string.IsNullOrWhiteSpace(policy.Purpose))
            {
                throw new ArgumentException("LLM purpose policy name must not be empty.", nameof(policies));
            }

            if (string.IsNullOrWhiteSpace(policy.SystemPrompt))
            {
                throw new ArgumentException($"SystemPrompt must not be empty for purpose '{policy.Purpose}'.", nameof(policies));
            }

            if (!map.TryAdd(policy.Purpose, policy))
            {
                throw new ArgumentException($"Duplicate LLM purpose policy registration: '{policy.Purpose}'.", nameof(policies));
            }
        }

        _policies = map.ToFrozenDictionary(StringComparer.Ordinal);
    }

    public IReadOnlyCollection<string> RegisteredPurposes => _policies.Keys;

    public bool TryGetPolicy(string purpose, out LlmPurposePolicy? policy)
    {
        if (string.IsNullOrWhiteSpace(purpose))
        {
            policy = null;
            return false;
        }

        return _policies.TryGetValue(purpose, out policy);
    }
}
