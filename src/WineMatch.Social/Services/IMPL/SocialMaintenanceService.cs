using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.Services.IMPL;

public sealed class SocialMaintenanceService : ISocialMaintenanceService
{
    private readonly IUserDataSubService _userData;

    public SocialMaintenanceService(IUserDataSubService userData)
    {
        _userData = userData;
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _userData.DeleteAsync(userId, ct);
    }
}
