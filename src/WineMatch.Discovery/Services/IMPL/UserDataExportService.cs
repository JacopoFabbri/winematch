using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.Services.IMPL;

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
