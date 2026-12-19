namespace TicketFlow.Domain.Common;

/// <summary>
/// Immutable monetary value object stored in integer cents (never floating-point).
/// </summary>
public readonly record struct Money
{
    public long Cents { get; }
    public string Currency { get; }

    public Money(long cents, string currency)
    {
        if (cents < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(cents), "Money amount cannot be negative.");
        }

        ArgumentException.ThrowIfNullOrWhiteSpace(currency);
        var normalized = currency.Trim().ToUpperInvariant();
        if (normalized.Length != 3)
        {
            throw new ArgumentException("Currency must be a 3-letter ISO-4217 code.", nameof(currency));
        }

        Cents = cents;
        Currency = normalized;
    }

    public static Money Zero(string currency = "MAD") => new(0, currency);

    public Money Add(Money other)
    {
        if (!string.Equals(Currency, other.Currency, StringComparison.Ordinal))
        {
            throw new InvalidOperationException($"Currency mismatch: cannot add {other.Currency} to {Currency}.");
        }

        return new Money(checked(Cents + other.Cents), Currency);
    }

    public Money Multiply(int quantity)
    {
        if (quantity < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quantity), "Quantity cannot be negative.");
        }

        return new Money(checked(Cents * quantity), Currency);
    }
}
