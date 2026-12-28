using WineMatch.Social.Models;

namespace WineMatch.Social.Repositories.INT;

public interface IPostRepository
{
    /// <summary>Adds the post with its tags in one transaction; false when the id exists already.</summary>
    Task<bool> TryAddAsync(Post post, IReadOnlyList<string> taggedUserIds, CancellationToken ct);

    Task<Post?> GetAsync(Guid postId, CancellationToken ct);

    Task<bool> IsTaggedAsync(Guid postId, string userId, CancellationToken ct);

    Task<IReadOnlyList<PostTag>> ListTagsAsync(IReadOnlyList<Guid> postIds, CancellationToken ct);

    Task<IReadOnlyList<PostStats>> ListStatsAsync(IReadOnlyList<Guid> postIds, string viewerId, CancellationToken ct);

    /// <summary>The author's posts older than the cursor, newest first.</summary>
    Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct);

    /// <summary>Posts of the given authors or tagging the viewer, older than the cursor, newest first.</summary>
    Task<IReadOnlyList<Post>> ListFeedAsync(IReadOnlyList<string> authorIds, string viewerId, PostCursor? before, int limit, CancellationToken ct);

    /// <summary>Deletes the post (tags, likes and comments with it) only if the user wrote it.</summary>
    Task<bool> DeleteAsync(Guid postId, string authorId, CancellationToken ct);

    Task<DeletedUserPosts> DeleteUserAsync(string userId, CancellationToken ct);
}
