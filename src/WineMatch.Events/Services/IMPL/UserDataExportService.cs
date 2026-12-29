using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.Services.IMPL;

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
