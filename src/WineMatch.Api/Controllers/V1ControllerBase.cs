using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>Public v1 controllers: the user id always comes from the session, never from the request.</summary>
public abstract class V1ControllerBase : ControllerBase
{
    /// <summary>The fallback policy guarantees a signed-in user; a session without <c>sub</c> is a broken cookie.</summary>
    protected string CurrentUserId
    {
        get
        {
            return User.FindFirstValue(WineMatchClaims.Subject)
                ?? throw new WineMatchException(ErrorCodes.Unauthenticated, "The session has no subject.", StatusCodes.Status401Unauthorized);
        }
    }

    protected bool IsAdmin
    {
        get
        {
            return User.IsInRole(WineMatchRoles.Admin);
        }
    }
}
