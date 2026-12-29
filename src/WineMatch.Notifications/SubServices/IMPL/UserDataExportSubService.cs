using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed class UserDataExportSubService : IUserDataExportSubService
{
    private readonly IUserDataExportRepository _export;

    public UserDataExportSubService(IUserDataExportRepository export)
    {
        _export = export;
    }

    public Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        return _export.ExportAsync(userId, ct);
    }
}
