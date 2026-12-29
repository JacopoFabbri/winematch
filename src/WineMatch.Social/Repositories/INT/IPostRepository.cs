using WineMatch.Social.Models;

namespace WineMatch.Social.Repositories.INT;

public interface IPostRepository
{
    /// <summary>Adds the post with its tags in one transaction; false when the id exists already.</summary>
    Task<bool> TryAddAsync(Post post, IReadOnlyList<string> taggedUserIds, CancellationToken ct);

    Task<Post?> GetAsync(Guid postId, CancellationToken ct);

    Task<bool> IsTaggedAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>False when the user was not tagged.</summary>
    Task<bool> RemoveTagAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>Without the tags of <paramref name="hiddenUserIds"/>.</summary>
    Task<IReadOnlyList<PostTag>> ListTagsAsync(IReadOnlyList<Guid> postIds, IReadOnlyList<string> hiddenUserIds, CancellationToken ct);

    /// <summary>The comments of <paramref name="hiddenUserIds"/> are not counted, as they are not listed.</summary>
    Task<IReadOnlyList<PostStats>> ListStatsAsync(IReadOnlyList<Guid> postIds, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct);

    /// <summary>The author's posts older than the cursor, newest first.</summary>
    Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct);

    /// <summary>Posts of the given authors or tagging the viewer, never of <paramref name="hiddenUserIds"/>, older than the cursor, newest first.</summary>
    Task<IReadOnlyList<Post>> ListFeedAsync(IReadOnlyList<string> authorIds, string viewerId, IReadOnlyList<string> hiddenUserIds, PostCursor? before, int limit, CancellationToken ct);

    /// <summary>Deletes the post (tags, likes and comments with it) only if the user wrote it.</summary>
    Task<bool> DeleteAsync(Guid postId, string authorId, CancellationToken ct);

    Task<DeletedUserPosts> DeleteUserAsync(string userId, CancellationToken ct);
}
