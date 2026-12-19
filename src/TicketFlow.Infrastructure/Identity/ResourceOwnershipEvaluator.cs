namespace TicketFlow.Infrastructure.Identity;

using System.Security.Claims;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;

/// <summary>
/// Pure server-side resource-ownership evaluator (anti-BOLA / T04 / T08)
/// consumed by ASP.NET Core <c>AuthorizationHandler</c>s in TicketFlow.Api.
/// </summary>
public static class ResourceOwnershipEvaluator
{
    public static bool IsOrderOwner(ClaimsPrincipal? principal, Order? order)
    {
        if (order is null)
        {
            return false;
        }

        var userId = KeycloakClaimsExtractor.ExtractUserId(principal);
        return !string.IsNullOrWhiteSpace(userId) &&
               string.Equals(order.BuyerId, userId, StringComparison.Ordinal);
    }

    public static bool IsEventOwner(ClaimsPrincipal? principal, Event? @event)
    {
        if (@event is null)
        {
            return false;
        }

        var userId = KeycloakClaimsExtractor.ExtractUserId(principal);
        return !string.IsNullOrWhiteSpace(userId) &&
               string.Equals(@event.OrganizerId, userId, StringComparison.Ordinal);
    }
}
