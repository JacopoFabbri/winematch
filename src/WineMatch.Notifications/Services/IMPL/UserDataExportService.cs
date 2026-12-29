using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.Services.IMPL;

public sealed class UserDataExportService : IUserDataExportService
{
    private readonly IUserDataExportSubService _export;

    public UserDataExportService(IUserDataExportSubService export)
    {
        _export = export;
    }

    public Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        return _export.ExportAsync(userId, ct);
    }
}
