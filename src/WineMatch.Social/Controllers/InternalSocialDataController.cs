using Microsoft.AspNetCore.Mvc;
using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;

namespace WineMatch.Social.Controllers;

[ApiController]
[Route("internal/social/users/{userId}/data")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalSocialDataController : ControllerBase
{
    private readonly ISocialMaintenanceService _maintenance;

    public InternalSocialDataController(ISocialMaintenanceService maintenance)
    {
        _maintenance = maintenance;
    }

    /// <summary>Returns the ids of the deleted posts: the gateway then deletes their photos.</summary>
    [HttpDelete]
    public Task<UserDataDeletion> Delete(string userId, CancellationToken ct)
    {
        return _maintenance.DeleteUserDataAsync(userId, ct);
    }
}
