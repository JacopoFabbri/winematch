using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Services.INT;

public interface ILikeService
{
    /// <summary>Throws <c>CANNOT_LIKE_SELF</c> and <c>PROFILE_NOT_FOUND</c>.</summary>
    Task LikeAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task UnlikeAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<LikeState> GetStateAsync(string fromUserId, string toUserId, CancellationToken ct);

    Task<ReceivedLikePage> ListReceivedAsync(string userId, int? page, int? pageSize, CancellationToken ct);
}
