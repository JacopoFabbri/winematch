using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.Services.IMPL;

public sealed class SocialMaintenanceService : ISocialMaintenanceService
{
    private readonly IUserDataSubService _userData;
    private readonly IDrinkCountSubService _drinkCounts;
    private readonly TimeProvider _time;

    public SocialMaintenanceService(IUserDataSubService userData, IDrinkCountSubService drinkCounts, TimeProvider time)
    {
        _userData = userData;
        _drinkCounts = drinkCounts;
        _time = time;
    }

    public async Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var drinks = await _drinkCounts.ListDrinkIdsAsync(userId, ct);
        var deleted = await _userData.DeleteAsync(userId, ct);
        await _drinkCounts.PublishAsync(drinks, _time.GetUtcNow(), ct);
        return deleted;
    }
}
