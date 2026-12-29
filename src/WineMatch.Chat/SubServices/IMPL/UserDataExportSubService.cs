using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.SubServices.IMPL;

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
