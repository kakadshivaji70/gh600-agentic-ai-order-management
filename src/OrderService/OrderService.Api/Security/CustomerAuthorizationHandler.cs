using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;

namespace OrderService.Api.Security;

public sealed class CustomerAuthorizationHandler : AuthorizationHandler<CustomerAuthorizationRequirement, Guid>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        CustomerAuthorizationRequirement requirement,
        Guid customerId)
    {
        if (customerId == Guid.Empty)
        {
            return Task.CompletedTask;
        }

        if (context.User.IsInRole("OrderAdmin"))
        {
            context.Succeed(requirement);
            return Task.CompletedTask;
        }

        var customerClaim = context.User.FindFirst("customer_id")?.Value;
        if (Guid.TryParse(customerClaim, out var authorizedCustomerId) &&
            authorizedCustomerId == customerId)
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
