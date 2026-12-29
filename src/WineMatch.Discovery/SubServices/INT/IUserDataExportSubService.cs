using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
