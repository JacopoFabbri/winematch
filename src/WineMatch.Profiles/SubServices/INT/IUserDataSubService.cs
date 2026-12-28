using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface IUserDataSubService
{
    /// <summary>Idempotent: a second call removes nothing.</summary>
    Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct);
}
