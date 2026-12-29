using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>Suspending and reactivating an account, from the reports of <see cref="AdminReportsController"/>.</summary>
[ApiController]
[Route("api/v1/admin/users/{userId}/suspension")]
[Authorize(Policy = WineMatchPolicies.Admin)]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class AdminSuspensionsController : V1ControllerBase
{
    private readonly IModerationService _moderation;

    public AdminSuspensionsController(IModerationService moderation)
    {
        _moderation = moderation;
    }

    [HttpPut]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Suspend(string userId, CancellationToken ct)
    {
        await _moderation.SuspendAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpDelete]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reactivate(string userId, CancellationToken ct)
    {
        await _moderation.ReactivateAsync(CurrentUserId, userId, ct);
        return NoContent();
    }
}
