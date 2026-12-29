using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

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
