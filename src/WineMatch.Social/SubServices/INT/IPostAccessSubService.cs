using WineMatch.Social.Models;

namespace WineMatch.Social.SubServices.INT;

/// <summary>
/// Who sees a post: its author, the accepted followers of the author and the tagged users (a tag no longer counts when
/// the author and the tagged user blocked each other). Everyone else gets POST_NOT_FOUND (404), as if the post did not
/// exist.
/// </summary>
public interface IPostAccessSubService
{
    /// <summary>Throws POST_NOT_FOUND (404).</summary>
    Task<Post> RequireVisibleAsync(Guid postId, string viewerId, CancellationToken ct);

    /// <summary>The author's own posts list; throws POSTS_PRIVATE (403) to a viewer who does not follow the author.</summary>
    Task RequireCanSeeAuthorAsync(string viewerId, string authorId, CancellationToken ct);
}
