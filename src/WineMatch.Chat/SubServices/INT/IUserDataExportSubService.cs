using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
