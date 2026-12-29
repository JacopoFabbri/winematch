using System.Text.Json;
using WineMatch.Api.Models.Social;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Social service (posts). Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface ISocialClient
{
    /// <summary>Throws VALIDATION_FAILED, DRINK_NOT_FOUND or DRINK_NOT_APPROVED.</summary>
    Task<PostDto> CreatePostAsync(string userId, CreatePostDto request, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND also for a post the viewer may not see.</summary>
    Task<PostDto> GetPostAsync(Guid postId, string viewerId, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND.</summary>
    Task DeletePostAsync(string userId, Guid postId, CancellationToken ct);

    /// <summary>Takes the tag of the user off the post; nothing happens when there is none.</summary>
    Task UntagAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>Throws POSTS_PRIVATE.</summary>
    Task<PostPageDto> ListPostsAsync(string ownerId, string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct);

    Task<PostPageDto> FeedAsync(string userId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct);

    Task<PostLikeStateDto> LikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<PostLikeStateDto> UnlikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<CommentPageDto> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND, and POST_NOT_FOUND when the viewer may not see the post.</summary>
    Task<CommentDto> GetCommentAsync(Guid postId, Guid commentId, string viewerId, CancellationToken ct);

    Task<CommentDto> AddCommentAsync(Guid postId, string userId, AddCommentDto request, CancellationToken ct);

    /// <summary>Throws COMMENT_NOT_FOUND.</summary>
    Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task<SocialUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
