using Microsoft.AspNetCore.Mvc;
using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;

namespace WineMatch.Social.Controllers;

/// <summary>Called by the gateway only, with the user id taken from the session (never from the browser).</summary>
[ApiController]
[Route("internal/social/users/{userId}/export")]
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
