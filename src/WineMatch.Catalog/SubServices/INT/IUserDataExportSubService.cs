using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

public interface IUserDataExportSubService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
