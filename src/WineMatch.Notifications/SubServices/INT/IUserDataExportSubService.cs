using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
