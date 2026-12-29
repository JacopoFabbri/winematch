using WineMatch.Events.Models;

namespace WineMatch.Events.SubServices.INT;

public interface IUserDataSubService
{
    Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct);
}
