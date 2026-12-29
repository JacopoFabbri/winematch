using Microsoft.AspNetCore.Mvc;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;

namespace WineMatch.Notifications.Controllers;

/// <summary>Called by the gateway only, with the user id taken from the session (never from the browser).</summary>
[ApiController]
[Route("internal/notifications/users/{userId}/export")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalUserDataExportController : ControllerBase
{
    private readonly IUserDataExportService _export;

    public InternalUserDataExportController(IUserDataExportService export)
    {
        _export = export;
    }

    [HttpGet]
    public Task<UserDataExport> Get(string userId, CancellationToken ct)
    {
        return _export.ExportAsync(userId, ct);
    }
}
