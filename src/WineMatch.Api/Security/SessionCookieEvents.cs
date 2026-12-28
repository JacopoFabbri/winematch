using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;

namespace WineMatch.Api.Security;

/// <summary>
/// API calls without a session get a 401/403 ProblemDetails instead of a redirect:
/// the frontend decides when to navigate to the login page.
/// </summary>
internal sealed class SessionCookieEvents : CookieAuthenticationEvents
{
    private readonly IProblemDetailsService _problemDetails;

    public SessionCookieEvents(IProblemDetailsService problemDetails)
    {
        _problemDetails = problemDetails;
    }

    public override Task RedirectToLogin(RedirectContext<CookieAuthenticationOptions> context)
    {
        return WriteProblemAsync(context.HttpContext, StatusCodes.Status401Unauthorized);
    }

    public override Task RedirectToAccessDenied(RedirectContext<CookieAuthenticationOptions> context)
    {
        return WriteProblemAsync(context.HttpContext, StatusCodes.Status403Forbidden);
    }

    private async Task WriteProblemAsync(HttpContext httpContext, int statusCode)
    {
        httpContext.Response.StatusCode = statusCode;
        await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails { Status = statusCode },
        });
    }
}
