using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Security;

/// <summary>
/// An authenticated account without a WineMatch role gets 403 <c>ACCOUNT_NO_ACCESS</c>, so the frontend can show
/// the "no access" page; every other outcome goes to the default handler (401/403 of the authentication schemes).
/// </summary>
internal sealed class GatewayAuthorizationResultHandler : IAuthorizationMiddlewareResultHandler
{
    private readonly AuthorizationMiddlewareResultHandler fallback = new();

    private readonly IProblemDetailsService _problemDetails;

    public GatewayAuthorizationResultHandler(IProblemDetailsService problemDetails)
    {
        _problemDetails = problemDetails;
    }

    public async Task HandleAsync(RequestDelegate next, HttpContext context, AuthorizationPolicy policy, PolicyAuthorizationResult authorizeResult)
    {
        if (authorizeResult.Forbidden && authorizeResult.AuthorizationFailure?.FailedRequirements.Contains(ApplicationAccessRequirement.Instance) == true)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            var problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden };
            problem.Extensions[ProblemDetailsExtensionKeys.Code] = ErrorCodes.AccountNoAccess;
            await _problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
            return;
        }

        await fallback.HandleAsync(next, context, policy, authorizeResult);
    }
}
