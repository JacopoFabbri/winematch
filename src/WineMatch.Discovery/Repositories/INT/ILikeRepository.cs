using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Repositories.INT;

public interface ILikeRepository
{
    /// <summary>Idempotent: liking twice keeps the first time. Returns whether the like is new.</summary>
    Task<bool> AddAsync(TasteLike tasteLike, CancellationToken ct);

    /// <summary>Returns whether there was a like to remove.</summary>
    Task<bool> RemoveAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<bool> ExistsAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<ReceivedLikePage> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct);

    /// <summary>Likes given and received.</summary>
    Task<int> DeleteUserDataAsync(string userId, CancellationToken ct);
}
