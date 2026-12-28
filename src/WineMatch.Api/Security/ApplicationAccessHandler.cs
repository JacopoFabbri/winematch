using Microsoft.AspNetCore.Authorization;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Security;

/// <summary>Succeeds when the session has one of the roles that open WineMatch.</summary>
internal sealed class ApplicationAccessHandler : AuthorizationHandler<ApplicationAccessRequirement>
{
    protected override Task HandleRequirementAsync(AuthorizationHandlerContext context, ApplicationAccessRequirement requirement)
    {
        if (WineMatchRoles.Access.Any(context.User.IsInRole))
        {
            context.Succeed(requirement);
        }

        return Task.CompletedTask;
    }
}
