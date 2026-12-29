using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The 18+ check that opens the application. Open to every account (it is how an account gets the user role). The
/// callback is a browser navigation: errors go back to the no-access page with <c>?error=CODE</c>, success goes through
/// the login again so the session cookie carries the new role (Keycloak still has its session: no password asked).
/// </summary>
[ApiController]
[Route("api/v1/age-verification")]
[Authorize(Policy = WineMatchPolicies.Account)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AgeVerificationController : V1ControllerBase
{
    private const string HomeUrl = "/";
    private const string RefreshSessionUrl = "/api/v1/auth/login?returnUrl=%2F";
    private const string NoAccessUrl = "/no-access?error=";
    private const string CallbackAction = "callback";

    private readonly IAgeVerificationService _verification;

    public AgeVerificationController(IAgeVerificationService verification)
    {
        _verification = verification;
    }

    [HttpPost]
    public async Task<AgeVerificationStartResult> Start(CancellationToken ct)
    {
        if (User.IsInRole(WineMatchRoles.User))
        {
            return new AgeVerificationStartResult(HomeUrl);
        }

        var callback = new Uri(Request.Scheme + "://" + Request.Host + Request.PathBase + "/api/v1/age-verification/" + CallbackAction);
        var url = await _verification.StartAsync(CurrentUserId, callback, ct);
        return new AgeVerificationStartResult(url.ToString());
    }

    [HttpGet(CallbackAction)]
    public async Task<IActionResult> Callback([FromQuery] string? state, CancellationToken ct)
    {
        try
        {
            var adult = await _verification.CompleteAsync(CurrentUserId, state, Request.Query, ct);
            return Redirect(adult ? RefreshSessionUrl : NoAccessUrl + ErrorCodes.AgeVerificationRefused);
        }
        catch (WineMatchException error)
        {
            return Redirect(NoAccessUrl + Uri.EscapeDataString(error.Code));
        }
    }
}
