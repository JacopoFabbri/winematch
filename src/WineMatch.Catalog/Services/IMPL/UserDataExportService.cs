using WineMatch.Catalog.Models;
using WineMatch.Catalog.Services.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.Services.IMPL;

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
