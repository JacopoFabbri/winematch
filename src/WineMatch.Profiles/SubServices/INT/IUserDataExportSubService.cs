using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
