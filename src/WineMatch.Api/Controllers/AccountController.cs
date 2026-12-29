using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The account itself. Open to every account, also without the user role (the right to erasure does not depend on
/// the age check).
/// </summary>
[ApiController]
[Route("api/v1/account")]
[Authorize(Policy = WineMatchPolicies.Account)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AccountController : V1ControllerBase
{
    private const string ExportContentType = "application/zip";
    private const string ExportFileName = "winematch-data.zip";

    private readonly IAccountService _accounts;

    public AccountController(IAccountService accounts)
    {
        _accounts = accounts;
    }

    /// <summary>
    /// A copy of all the user's data (GDPR portability) as a ZIP: one JSON per service and the user's photos. Encrypted
    /// chat content is not included, the server cannot read it.
    /// </summary>
    [HttpGet("export")]
    [EnableRateLimiting(RateLimitPolicies.Export)]
    [ProducesResponseType<FileStreamResult>(StatusCodes.Status200OK, ExportContentType)]
    public async Task<FileStreamResult> Export(CancellationToken ct)
    {
        var archive = await _accounts.ExportAsync(CurrentUserId, ct);
        Response.Headers.CacheControl = "no-store";
        return File(archive, ExportContentType, ExportFileName);
    }

    /// <summary>Deletes the account and all its data, then closes the session (the browser goes to the login page).</summary>
    [HttpPost("delete")]
    public async Task<IActionResult> Delete(DeleteAccountV1Request request, CancellationToken ct)
    {
        if (!request.Confirm)
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "The deletion was not confirmed.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("confirm", FieldErrorCodes.Required) } });
        }

        await _accounts.DeleteAsync(CurrentUserId, ct);
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return NoContent();
    }
}
