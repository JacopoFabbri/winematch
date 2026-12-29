using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostCommentSubService
{
    /// <summary>Throws VALIDATION_FAILED (empty or too long text). Idempotent on the id.</summary>
    Task<CreatedComment> AddAsync(Post post, string userId, AddCommentRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Without the comments of <paramref name="hiddenUserIds"/> (blocks).</summary>
    Task<CommentPage> ListAsync(Guid postId, IReadOnlyList<string> hiddenUserIds, PageRequest page, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND (404), also for a comment of another post.</summary>
    Task<PostComment> GetAsync(Guid postId, Guid commentId, CancellationToken ct);

    /// <summary>
    /// The author of a comment may always delete it, also when they no longer see the post; anyone else must be the
    /// author of the post, or gets COMMENT_NOT_FOUND (404).
    /// </summary>
    void RequirePostAuthor(Post post, PostComment comment, string userId);

    Task DeleteAsync(PostComment comment, CancellationToken ct);
}
