namespace TicketFlow.Api.Authentication;

using Microsoft.AspNetCore.Authorization;
using TicketFlow.Domain.Catalog;
using TicketFlow.Domain.Ordering;
using TicketFlow.Infrastructure.Identity;

/// <summary>
/// Requirement for resource-level ownership authorization (anti-BOLA / T04 / T08).
/// </summary>
public sealed class ResourceOwnershipRequirement : IAuthorizationRequirement;

/// <summary>
/// Verifies that the authenticated user (<c>sub</c>) owns the target <see cref="Order"/> (<c>BuyerId</c>).
/// Coordinated with Member A (DEV-11 / OrderingModule).
/// </summary>
public sealed class OrderOwnershipHandler : AuthorizationHandler<ResourceOwnershipRequirement, Order>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnershipRequirement requirement,
        Order resource)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);
        ArgumentNullException.ThrowIfNull(resource);

        if (ResourceOwnershipEvaluator.IsOrderOwner(context.User, resource))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}

/// <summary>
/// Verifies that the authenticated user (<c>sub</c>) owns the target <see cref="Event"/> (<c>OrganizerId</c>).
/// Coordinated with Member A (DEV-11 / CatalogModule).
/// </summary>
public sealed class EventOwnershipHandler : AuthorizationHandler<ResourceOwnershipRequirement, Event>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        ResourceOwnershipRequirement requirement,
        Event resource)
    {
        ArgumentNullException.ThrowIfNull(context);
        ArgumentNullException.ThrowIfNull(requirement);
        ArgumentNullException.ThrowIfNull(resource);

        if (ResourceOwnershipEvaluator.IsEventOwner(context.User, resource))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
