using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>Session endpoints of the BFF: the browser only ever holds the gateway cookie.</summary>
[ApiController]
[Route("api/v1/auth")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed partial class AuthController : ControllerBase
{
    private const string DefaultReturnUrl = "/";

    /// <summary>OIDC Initiating User Registration: Keycloak shows the registration form.</summary>
    private const string CreatePrompt = "create";

    private readonly ISessionService _session;
    private readonly ILogger<AuthController> _logger;

    public AuthController(ISessionService session, ILogger<AuthController> logger)
    {
        _session = session;
        _logger = logger;
    }

    /// <summary>
    /// Browser navigation (not fetch): redirects to Keycloak, then back to <paramref name="returnUrl"/>.
    /// With <paramref name="register"/> Keycloak opens its registration page instead of the login (<c>prompt=create</c>).
    /// The challenge runs here, not in a <see cref="ChallengeResult"/>, to catch an unreachable Keycloak: on a page
    /// navigation a ProblemDetails answer is not shown as an error, and Safari on iPhone downloads it as a file.
    /// </summary>
    [HttpGet("login")]
    [AllowAnonymous]
    public async Task<IActionResult> Login([FromQuery] string? returnUrl, [FromQuery] bool register = false)
    {
        var properties = new OpenIdConnectChallengeProperties { RedirectUri = SafeReturnUrl(returnUrl), Prompt = register ? CreatePrompt : null };
        try
        {
            await HttpContext.ChallengeAsync(OpenIdConnectDefaults.AuthenticationScheme, properties);
            return new EmptyResult();
        }
        catch (Exception ex) when (!HttpContext.RequestAborted.IsCancellationRequested && !Response.HasStarted)
        {
            LogLoginUnavailable(ex);
            return Redirect(GatewayOidcEvents.LoginUnavailableRedirect);
        }
    }

    /// <summary>
    /// Closes the local session and answers with the Keycloak end-session URL (<see cref="LogoutResult"/>).
    /// Anonymous on purpose: a stale or expired session must still be able to log out.
    /// </summary>
    [HttpPost("logout")]
    [AllowAnonymous]
    [ProducesResponseType<LogoutResult>(StatusCodes.Status200OK)]
    public IActionResult Logout()
    {
        return SignOut(
            new AuthenticationProperties { RedirectUri = DefaultReturnUrl },
            CookieAuthenticationDefaults.AuthenticationScheme,
            OpenIdConnectDefaults.AuthenticationScheme);
    }

    /// <summary>The caller's session; anonymous callers get <c>authenticated: false</c> instead of a 401.</summary>
    [HttpGet("me")]
    [AllowAnonymous]
    public Task<CurrentUserResult> Me(CancellationToken ct)
    {
        return _session.GetAsync(User, ct);
    }

    private string SafeReturnUrl(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl) ? returnUrl : DefaultReturnUrl;
    }

    [LoggerMessage(Level = LogLevel.Error, Message = "The login could not start: the identity provider does not answer")]
    private partial void LogLoginUnavailable(Exception exception);
}
