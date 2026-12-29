using WineMatch.Api.Models.V1;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.Services.INT;

/// <summary>Tasting posts with names, avatars and photo URLs, as the viewer sees them.</summary>
public interface IPostViewService
{
    /// <summary>
    /// Multipart (<c>post</c> JSON and <c>photo</c>). Throws VALIDATION_FAILED, PHOTO_INVALID, PHOTO_TOO_LARGE,
    /// DRINK_NOT_FOUND or DRINK_NOT_APPROVED.
    /// </summary>
    Task<PostResult> CreateAsync(string userId, string? contentType, Stream body, CancellationToken ct);

    Task<PostResult> GetAsync(Guid postId, string viewerId, CancellationToken ct);

    Task DeleteAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>Throws POSTS_PRIVATE (403) to who does not follow the owner.</summary>
    Task<PostPageResult> ListAsync(string ownerId, string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct);

    Task<PostPageResult> FeedAsync(string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct);

    Task<PostLikeResult> LikeAsync(Guid postId, string userId, CancellationToken ct);

    Task<PostLikeResult> UnlikeAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>The user takes themselves off a post they are tagged in; nothing happens when they are not.</summary>
    Task UntagAsync(Guid postId, string userId, CancellationToken ct);

    Task<CommentPageResult> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct);

    Task<CommentResult> AddCommentAsync(Guid postId, string userId, AddCommentV1Request request, CancellationToken ct);

    Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND also when the viewer may not see the post.</summary>
    Task<StoredFile> OpenPhotoAsync(Guid postId, string viewerId, CancellationToken ct);
}
