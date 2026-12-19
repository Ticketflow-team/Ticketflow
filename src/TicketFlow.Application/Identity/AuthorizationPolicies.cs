namespace TicketFlow.Application.Identity;

/// <summary>
/// Canonical authorization policy names defined in Architecture-Application-TicketFlow.md §8 (DEV-11).
/// Role policies are owned by Member B; resource-ownership policies are coordinated with Members A and D.
/// </summary>
public static class AuthorizationPolicies
{
    public const string ClientOnly = nameof(ClientOnly);
    public const string OrganizerOnly = nameof(OrganizerOnly);
    public const string AdminOnly = nameof(AdminOnly);
    public const string ControllerOnly = nameof(ControllerOnly);

    public const string ClientOwnsOrder = nameof(ClientOwnsOrder);
    public const string OrganizerOwnsEvent = nameof(OrganizerOwnsEvent);
    public const string ClientOwnsTicket = nameof(ClientOwnsTicket);
}
