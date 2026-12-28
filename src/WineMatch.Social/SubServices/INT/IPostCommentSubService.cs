using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostCommentSubService
{
    /// <summary>Throws VALIDATION_FAILED (empty or too long text). Idempotent on the id.</summary>
    Task<CreatedComment> AddAsync(Post post, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct);

    Task<CommentPage> ListAsync(Guid postId, PageRequest page, CancellationToken ct);

    /// <summary>
    /// The author of the comment or of the post may delete it; anyone else, or a comment of another post, gets
    /// COMMENT_NOT_FOUND (404).
    /// </summary>
    Task DeleteAsync(Post post, Guid commentId, string userId, CancellationToken ct);
}
