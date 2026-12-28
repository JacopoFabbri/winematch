using WineMatch.Social.Models;

namespace WineMatch.Social.Repositories.INT;

public interface IPostLikeRepository
{
    /// <summary>False when the like exists already.</summary>
    Task<bool> TryAddAsync(PostLike postLike, CancellationToken ct);

    Task<bool> DeleteAsync(Guid postId, string userId, CancellationToken ct);

    Task<int> CountAsync(Guid postId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
