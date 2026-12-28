using Microsoft.AspNetCore.Mvc;
using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.Controllers;

[ApiController]
[Route("internal/chat/users/{userId}/data")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalChatDataController : ControllerBase
{
    private readonly IChatMaintenanceService _maintenance;

    public InternalChatDataController(IChatMaintenanceService maintenance)
    {
        _maintenance = maintenance;
    }

    [HttpDelete]
    public Task<UserDataDeletion> Delete(string userId, CancellationToken ct)
    {
        return _maintenance.DeleteUserDataAsync(userId, ct);
    }
}
