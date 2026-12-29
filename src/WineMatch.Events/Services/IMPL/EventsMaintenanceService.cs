using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;
using WineMatch.Events.SubServices.INT;

namespace WineMatch.Events.Services.IMPL;

public sealed class EventsMaintenanceService : IEventsMaintenanceService
{
    private readonly IUserDataSubService _userData;

    public EventsMaintenanceService(IUserDataSubService userData)
    {
        _userData = userData;
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _userData.DeleteAsync(userId, ct);
    }
}
