using Microsoft.AspNetCore.Authorization;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Security;

/// <summary>
/// Succeeds when the session has one of the roles that open WineMatch and the account is not suspended. The role alone
/// is not enough: it was copied into the session cookie at the login and stays there for the life of the session.
/// </summary>
internal sealed class ApplicationAccessHandler : AuthorizationHandler<ApplicationAccessRequirement>
{
    private readonly ISuspensionSubService _suspensions;

    public ApplicationAccessHandler(ISuspensionSubService suspensions)
    {
        _suspensions = suspensions;
    }

    protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, ApplicationAccessRequirement requirement)
    {
        var ct = context.Resource is HttpContext http ? http.RequestAborted : CancellationToken.None;
        if (context.User.FindFirst(WineMatchClaims.Subject)?.Value is { } userId && await _suspensions.IsSuspendedAsync(userId, ct))
        {
            context.Fail(new AuthorizationFailureReason(this, ErrorCodes.AccountSuspended));
            return;
        }

        if (WineMatchRoles.Access.Any(context.User.IsInRole))
        {
            context.Succeed(requirement);
        }
    }
}
