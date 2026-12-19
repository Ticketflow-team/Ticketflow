namespace TicketFlow.Integration.Tests;

using StackExchange.Redis;

/// <summary>
/// Connexion partagee au Valkey de developpement (docker compose, service <c>cache</c>).
/// Si Valkey est injoignable (ex. CI sans service Valkey), <see cref="Available"/> est faux et
/// les tests se <b>skippent</b> (ils n'echouent pas) — on ne modifie pas le pipeline pour autant.
/// Chaine de connexion : <c>ConnectionStrings__Cache</c> / <c>TICKETFLOW_VALKEY</c>, defaut <c>127.0.0.1:6379</c>.
/// </summary>
public sealed class ValkeyFixture : IDisposable
{
    private readonly string _connectionString;

    public IConnectionMultiplexer? Multiplexer { get; }

    public bool Available => Multiplexer is { IsConnected: true };

    public string SkipReason =>
        $"Valkey injoignable sur '{_connectionString}'. Demarrer : sudo docker compose -f docker-compose.dev.yml up -d cache";

    public ValkeyFixture()
    {
        _connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Cache")
            ?? Environment.GetEnvironmentVariable("TICKETFLOW_VALKEY")
            ?? "127.0.0.1:6379";

        try
        {
            var options = ConfigurationOptions.Parse(_connectionString);
            options.AbortOnConnectFail = false;
            options.ConnectTimeout = 2000;
            options.ConnectRetry = 1;
            Multiplexer = ConnectionMultiplexer.Connect(options);
        }
        catch (RedisConnectionException)
        {
            Multiplexer = null;
        }
    }

    public void Dispose() => Multiplexer?.Dispose();
}
