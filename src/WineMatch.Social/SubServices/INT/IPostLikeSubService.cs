using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostLikeSubService
{
    /// <summary>True when the like is new.</summary>
    Task<bool> LikeAsync(Guid postId, string userId, DateTimeOffset now, CancellationToken ct);

    /// <summary>True when a like was removed.</summary>
    Task<bool> UnlikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<LikeState> StateAsync(Guid postId, bool liked, CancellationToken ct);
}
