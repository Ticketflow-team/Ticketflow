namespace TicketFlow.Infrastructure.Persistence;

using TicketFlow.Application.Abstractions;

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
