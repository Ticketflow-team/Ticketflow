namespace TicketFlow.Infrastructure.Persistence;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

/// <summary>
/// Fabrique design-time utilisee UNIQUEMENT par l'outillage EF Core
/// (<c>dotnet ef migrations add</c> / <c>dotnet ef database update</c>).
/// Elle n'est jamais executee au runtime applicatif.
/// La chaine de connexion est lue depuis l'environnement (<c>ConnectionStrings__Default</c>),
/// avec un repli developpement local construit a partir de variables d'environnement.
/// Aucun secret n'est code en dur (T13/T14).
/// </summary>
public sealed class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable("ConnectionStrings__Default")
            ?? BuildLocalDevConnectionString();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(connectionString)
            .Options;

        return new AppDbContext(options);
    }

    // Repli pour le poste de dev local : valeurs issues de l'environnement (.env / docker compose),
    // jamais de mot de passe en clair dans le code.
    private static string BuildLocalDevConnectionString()
    {
        var user = Environment.GetEnvironmentVariable("PG_USER") ?? "ticketflow";
        var password = Environment.GetEnvironmentVariable("PG_PASSWORD") ?? string.Empty;
        return $"Host=127.0.0.1;Port=5432;Database=ticketflow;Username={user};Password={password}";
    }
}
