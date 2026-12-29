using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.SubServices.IMPL;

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
