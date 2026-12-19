using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Common;
using Xunit;

namespace TicketFlow.Domain.Tests;

public class DomainContractTests
{
    [Fact]
    public void BaseEntity_GeneratesVersion7Guid()
    {
        var ev = new Event { Title = "Marrakech Jazz Festival" };
        Assert.NotEqual(Guid.Empty, ev.Id);
        Assert.Equal(7, ev.Id.Version);
    }

    [Fact]
    public void Money_UsesIntegerCents_AndEnforcesCurrencyMatch()
    {
        var a = new Money(15000, "mad");
        var b = new Money(5000, "MAD");

        var sum = a.Add(b);
        Assert.Equal(20000, sum.Cents);
        Assert.Equal("MAD", sum.Currency);

        var doubled = a.Multiply(2);
        Assert.Equal(30000, doubled.Cents);

        var eur = new Money(1000, "EUR");
        Assert.Throws<InvalidOperationException>(() => a.Add(eur));
        Assert.Throws<ArgumentOutOfRangeException>(() => new Money(-1, "MAD"));
    }

    [Fact]
    public void Result_EncapsulatesSuccessAndFailureWithoutExceptions()
    {
        var ok = Result.Ok(42);
        Assert.True(ok.IsSuccess);
        Assert.False(ok.IsFailure);
        Assert.Equal(42, ok.Value);

        var fail = Result.Fail<int>("ERR_INVALID", "Invalid input");
        Assert.False(fail.IsSuccess);
        Assert.True(fail.IsFailure);
        Assert.Equal("ERR_INVALID", fail.ErrorCode);
    }
}
