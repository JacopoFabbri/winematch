using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The 18+ self-declaration that opens the application. Open to every account (it is how an account gets the user
/// role); the answer says where the browser goes next (see <see cref="AgeVerificationResult"/>).
/// </summary>
[ApiController]
[Route("api/v1/age-verification")]
[Authorize(Policy = WineMatchPolicies.Account)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AgeVerificationController : V1ControllerBase
{
    private const string HomeUrl = "/";
    private const string RefreshSessionUrl = "/api/v1/auth/login?returnUrl=%2F";

    private readonly IAgeVerificationService _verification;

    public AgeVerificationController(IAgeVerificationService verification)
    {
        _verification = verification;
    }

    [HttpPost("declaration")]
    public async Task<AgeVerificationResult> Declare(DeclareAgeV1Request request, CancellationToken ct)
    {
        if (User.IsInRole(WineMatchRoles.User))
        {
            return new AgeVerificationResult(HomeUrl);
        }

        await _verification.DeclareAsync(CurrentUserId, request, ct);
        return new AgeVerificationResult(RefreshSessionUrl);
    }

    [HttpGet("declaration")]
    public async Task<AgeDeclarationResult> Get(CancellationToken ct)
    {
        var declaration = await _verification.GetAsync(CurrentUserId, ct);
        return new AgeDeclarationResult(declaration.BirthDate, declaration.DeclaredAt);
    }
}
