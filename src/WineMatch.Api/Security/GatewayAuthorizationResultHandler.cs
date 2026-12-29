using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Authorization.Policy;
using Microsoft.AspNetCore.Mvc;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Security;

/// <summary>
/// An authenticated account without a WineMatch role gets 403 <c>ACCOUNT_NO_ACCESS</c>, a suspended one
/// <c>ACCOUNT_SUSPENDED</c>, so the frontend can show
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
        if (authorizeResult.Forbidden && CodeOf(authorizeResult.AuthorizationFailure) is { } code)
        {
            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            var problem = new ProblemDetails { Status = StatusCodes.Status403Forbidden };
            problem.Extensions[ProblemDetailsExtensionKeys.Code] = code;
            await _problemDetails.TryWriteAsync(new ProblemDetailsContext { HttpContext = context, ProblemDetails = problem });
            return;
        }

        await fallback.HandleAsync(next, context, policy, authorizeResult);
    }

    private static string? CodeOf(AuthorizationFailure? failure)
    {
        if (failure is null)
        {
            return null;
        }

        if (failure.FailureReasons.Any(IsSuspension))
        {
            return ErrorCodes.AccountSuspended;
        }

        return failure.FailedRequirements.Contains(ApplicationAccessRequirement.Instance) ? ErrorCodes.AccountNoAccess : null;
    }

    private static bool IsSuspension(AuthorizationFailureReason reason)
    {
        return reason.Message == ErrorCodes.AccountSuspended;
    }
}
