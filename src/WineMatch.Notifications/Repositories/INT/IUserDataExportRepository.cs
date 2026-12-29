using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Repositories.INT;

public interface IUserDataExportRepository
{
    /// <summary>Empty lists (and nulls) for a user this service does not know.</summary>
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
