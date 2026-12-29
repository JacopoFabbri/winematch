using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Repositories.INT;

public interface IUserDataExportRepository
{
    /// <summary>Empty lists (and nulls) for a user this service does not know.</summary>
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
