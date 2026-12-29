using Microsoft.AspNetCore.Mvc;
using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;

namespace WineMatch.Events.Controllers;

[ApiController]
[Route("internal/events/users/{userId}/data")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalEventsDataController : ControllerBase
{
    private readonly IEventsMaintenanceService _maintenance;

    public InternalEventsDataController(IEventsMaintenanceService maintenance)
    {
        _maintenance = maintenance;
    }

    /// <summary>Returns the ids of the photos of the deleted events: the gateway then deletes their files.</summary>
    [HttpDelete]
    public Task<UserDataDeletion> Delete(string userId, CancellationToken ct)
    {
        return _maintenance.DeleteUserDataAsync(userId, ct);
    }
}
