using WineMatch.Social.Models;

namespace WineMatch.Social.Repositories.INT;

public interface IPostCommentRepository
{
    /// <summary>False when the id exists already.</summary>
    Task<bool> TryAddAsync(PostComment comment, CancellationToken ct);

    Task<PostComment?> GetAsync(Guid commentId, CancellationToken ct);

    /// <summary>Oldest first, as a conversation reads.</summary>
    Task<(IReadOnlyList<PostComment> Items, int Total)> ListAsync(Guid postId, PageRequest page, CancellationToken ct);

    Task<bool> DeleteAsync(Guid commentId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
