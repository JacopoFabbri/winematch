using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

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
