namespace TicketFlow.Integration.Tests;

using System.Net.Sockets;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using TicketFlow.Infrastructure.Persistence;

/// <summary>
/// Connexion partagée au PostgreSQL de développement (docker compose, service <c>postgres</c>).
/// Si la base est injoignable (ex. CI sans Postgres), <see cref="Available"/> est faux et les tests
/// se <b>skippent</b>. Chaîne : <c>ConnectionStrings__Default</c>, ou construite depuis
/// <c>PG_USER</c>/<c>PG_PASSWORD</c> (voir <c>.env</c>).
/// </summary>
public sealed class PostgresFixture : IDisposable
{
    private readonly string? _connectionString;

    public bool Available { get; }

    public string SkipReason => Available
        ? string.Empty
        : "PostgreSQL injoignable. Démarrer : sudo docker compose -f docker-compose.dev.yml up -d postgres, " +
          "puis exporter ConnectionStrings__Default (ou PG_USER/PG_PASSWORD depuis .env).";

    public PostgresFixture()
    {
        _connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? BuildFromEnv();

        Available = !string.IsNullOrWhiteSpace(_connectionString) && CanConnect(_connectionString);
    }

    public AppDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_connectionString)
            .Options;
        return new AppDbContext(options);
    }

    private static string? BuildFromEnv()
    {
        var password = Environment.GetEnvironmentVariable("PG_PASSWORD");
        if (string.IsNullOrWhiteSpace(password))
        {
            return null;
        }

        var user = Environment.GetEnvironmentVariable("PG_USER") ?? "ticketflow";
        return $"Host=127.0.0.1;Port=5432;Database=ticketflow;Username={user};Password={password};Timeout=3";
    }

    private static bool CanConnect(string connectionString)
    {
        try
        {
            var options = new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(connectionString)
                .Options;
            using var ctx = new AppDbContext(options);
            return ctx.Database.CanConnect();
        }
        catch (NpgsqlException)
        {
            return false;
        }
        catch (SocketException)
        {
            return false;
        }
    }

    public void Dispose()
    {
        // Rien à libérer : chaque test crée/dispose son propre contexte.
    }
}
