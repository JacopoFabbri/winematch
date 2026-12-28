using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IUserDataSubService
{
    /// <summary>The user's posts (with everything on them), tags, likes and comments; idempotent.</summary>
    Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct);
}
