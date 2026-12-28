using WineMatch.Social.Models;

namespace WineMatch.Social.Services.INT;

public interface ISocialMaintenanceService
{
    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
