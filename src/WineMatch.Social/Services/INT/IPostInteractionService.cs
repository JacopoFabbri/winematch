using WineMatch.Social.Models;

namespace WineMatch.Social.Services.INT;

/// <summary>Likes and comments: only for who sees the post (otherwise POST_NOT_FOUND, 404).</summary>
public interface IPostInteractionService
{
    Task<LikeState> LikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<LikeState> UnlikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<CommentPage> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>One comment, for a report. Throws COMMENT_NOT_FOUND (404).</summary>
    Task<CommentView> GetCommentAsync(Guid postId, Guid commentId, string viewerId, CancellationToken ct);

    Task<CommentView> AddCommentAsync(Guid postId, string userId, AddCommentRequest request, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND (404).</summary>
    Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct);
}
