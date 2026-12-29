using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Suspended accounts: the gateway writes them for the admins and refuses their requests.</summary>
[ApiController]
[Route("internal/suspensions")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalSuspensionsController : ControllerBase
{
    private readonly ISuspensionService _suspensions;

    public InternalSuspensionsController(ISuspensionService suspensions)
    {
        _suspensions = suspensions;
    }

    [HttpPut("users/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Suspend(string userId, SuspendRequest request, CancellationToken ct)
    {
        await _suspensions.SuspendAsync(userId, request, ct);
        return NoContent();
    }

    [HttpDelete("users/{userId}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Reactivate(string userId, CancellationToken ct)
    {
        await _suspensions.ReactivateAsync(userId, ct);
        return NoContent();
    }

    [HttpPost("lookup")]
    public Task<SuspendedUsers> Lookup(SuspensionLookupRequest request, CancellationToken ct)
    {
        return _suspensions.LookupAsync(request, ct);
    }
}
