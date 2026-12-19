namespace TicketFlow.Application.Abstractions;

public interface ITicketSigner
{
    string IssueRotatingToken(Guid ticketId, DateTimeOffset now);
    TicketTokenCheck Verify(string token, DateTimeOffset now);
}

public sealed record TicketTokenCheck(bool Valid, Guid? TicketId, string Reason);
