using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

/// <summary>The copy of a user's data, asked by the gateway for the user's download.</summary>
public interface IUserDataExportService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
