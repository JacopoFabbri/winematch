using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface ILikeSubService
{
    /// <summary>
    /// Idempotent; the card also counts as seen. Throws <c>CANNOT_LIKE_SELF</c> (400) and <c>PROFILE_NOT_FOUND</c>
    /// (404) when either user has no profile. Returns whether the like is new.
    /// </summary>
    Task<bool> LikeAsync(string fromUserId, string toUserId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Idempotent. Returns whether there was a like to remove.</summary>
    Task<bool> UnlikeAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<LikeState> GetStateAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<ReceivedLikePage> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct);
}
