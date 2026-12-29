using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
