using WineMatch.Events.Models;

namespace WineMatch.Events.Services.INT;

public interface IEventsMaintenanceService
{
    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
