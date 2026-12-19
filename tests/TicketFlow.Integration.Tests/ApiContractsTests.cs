using TicketFlow.Application.Contracts;
using Xunit;

namespace TicketFlow.Integration.Tests;

public class ApiContractsTests
{
    [Fact]
    public void T02_CreateOrderDto_MustNotExposeAnyPriceOrAmountProperty()
    {
        var properties = typeof(CreateOrderDto).GetProperties().Select(p => p.Name).ToArray();

        Assert.DoesNotContain("Amount", properties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("AmountCents", properties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("Price", properties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("PriceCents", properties, StringComparer.OrdinalIgnoreCase);
        Assert.DoesNotContain("OrganizerId", properties, StringComparer.OrdinalIgnoreCase);
        Assert.Contains("EventId", properties);
        Assert.Contains("Items", properties);
    }

    [Fact]
    public void OrderDto_ExposesServerAuthoritativeAmountAndCurrency()
    {
        var properties = typeof(OrderDto).GetProperties().Select(p => p.Name).ToArray();

        Assert.Contains("Id", properties);
        Assert.Contains("Status", properties);
        Assert.Contains("AmountCents", properties);
        Assert.Contains("Currency", properties);
        Assert.Contains("ClientSecret", properties);
        Assert.Contains("CreatedAt", properties);
    }

    [Fact]
    public void Dev06_FailClosedAndIdempotencyMiddlewares_ExistInApiLayer()
    {
        var repoRoot = FindRepoRoot();
        var middlewareDir = Path.Combine(repoRoot, "src", "TicketFlow.Api", "Middleware");

        Assert.True(File.Exists(Path.Combine(middlewareDir, "FailClosedExceptionMiddleware.cs")));
        Assert.True(File.Exists(Path.Combine(middlewareDir, "IdempotencyKeyMiddleware.cs")));
    }

    private static string FindRepoRoot()
    {
        var current = new DirectoryInfo(AppContext.BaseDirectory);
        while (current != null)
        {
            if (File.Exists(Path.Combine(current.FullName, "TicketFlow.slnx")) ||
                Directory.Exists(Path.Combine(current.FullName, ".git")))
            {
                return current.FullName;
            }
            current = current.Parent;
        }

        return Directory.GetCurrentDirectory();
    }
}
