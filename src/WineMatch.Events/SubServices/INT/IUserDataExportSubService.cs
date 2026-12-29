using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
