using WineMatch.Social.Models;

namespace WineMatch.Social.Services.INT;

public interface IPostService
{
    /// <summary>Throws VALIDATION_FAILED, DRINK_NOT_FOUND (404) or DRINK_NOT_APPROVED (409).</summary>
    Task<PostView> CreateAsync(string authorId, CreatePostRequest request, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND (404) also for a post the viewer may not see.</summary>
    Task<PostView> GetAsync(Guid postId, string viewerId, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND (404).</summary>
    Task DeleteAsync(Guid postId, string authorId, CancellationToken ct);

    /// <summary>
    /// The tagged user takes themselves off the post: a tag outlives the follow, so it is theirs to remove. Idempotent,
    /// and silent about a post that does not exist.
    /// </summary>
    Task UntagAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>Throws POSTS_PRIVATE (403) to a viewer who does not follow the owner.</summary>
    Task<PostPage> ListByAuthorAsync(string ownerId, string viewerId, PostCursor? before, int? limit, CancellationToken ct);

    Task<PostPage> ListFeedAsync(string viewerId, PostCursor? before, int? limit, CancellationToken ct);
}
