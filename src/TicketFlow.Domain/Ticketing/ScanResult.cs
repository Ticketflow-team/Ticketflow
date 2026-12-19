namespace TicketFlow.Domain.Ticketing;

public enum ScanResult
{
    Valid = 0,
    Expired = 1,
    AlreadyScanned = 2,
    InvalidSignature = 3
}
