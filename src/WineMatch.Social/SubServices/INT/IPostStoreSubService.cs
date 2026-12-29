using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

public interface IPostStoreSubService
{
    /// <summary>Idempotent on the id; a post id of another author throws POST_NOT_FOUND (404).</summary>
    Task<CreatedPost> CreateAsync(string authorId, PostDraft draft, DrinkRef drink, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct);

    /// <summary>Adds tags and counts as the viewer sees them: without the tags and comments of <paramref name="hiddenUserIds"/> (blocks).</summary>
    Task<PostView> ToViewAsync(Post post, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct);

    /// <summary>The page of views; a full page carries the cursor of the next one.</summary>
    Task<PostPage> ToPageAsync(IReadOnlyList<Post> posts, int limit, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct);

    /// <summary>Takes the tag of the user off the post; null when there was none (or no post).</summary>
    Task<Post?> UntagAsync(Guid postId, string userId, CancellationToken ct);

    /// <summary>Throws POST_NOT_FOUND (404) when the post is not there or the user did not write it.</summary>
    /// <summary>Returns the drink of the deleted post (its post count changes).</summary>
    Task<Guid> DeleteAsync(Guid postId, string authorId, CancellationToken ct);
}
