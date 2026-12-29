using WineMatch.Social.Models;

namespace WineMatch.Social.Services.INT;

/// <summary>The copy of a user's data, asked by the gateway for the user's download.</summary>
public interface IUserDataExportService
{
    Task<UserDataExport> ExportAsync(string userId, CancellationToken ct);
}
