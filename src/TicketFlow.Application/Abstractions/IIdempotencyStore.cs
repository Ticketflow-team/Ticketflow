namespace TicketFlow.Application.Abstractions;

public interface IIdempotencyStore
{
    Task<bool> TryBeginAsync(string key, TimeSpan ttl, CancellationToken ct = default);
    Task<string?> GetStoredResponseAsync(string key, CancellationToken ct = default);
    Task SaveResponseAsync(string key, string json, TimeSpan ttl, CancellationToken ct = default);
}
