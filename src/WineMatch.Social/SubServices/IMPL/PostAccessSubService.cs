using WineMatch.ServiceDefaults.Errors;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostAccessSubService : IPostAccessSubService
{
    private readonly IPostRepository _posts;
    private readonly IProfilesClient _profiles;

    public PostAccessSubService(IPostRepository posts, IProfilesClient profiles)
    {
        _posts = posts;
        _profiles = profiles;
    }

    public async Task<Post> RequireVisibleAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        var post = await _posts.GetAsync(postId, ct) ?? throw NotFound(postId);
        if (IsSelf(viewerId, post.AuthorId))
        {
            return post;
        }

        if (await _posts.IsTaggedAsync(postId, viewerId, ct))
        {
            // A block also removes the follows: nothing else could open the post.
            var blocked = (await _profiles.GetBlockedAsync(viewerId, ct)).All();
            return blocked.Contains(post.AuthorId, StringComparer.Ordinal) ? throw NotFound(postId) : post;
        }

        var relation = await _profiles.GetRelationAsync(viewerId, post.AuthorId, ct);
        return relation.CanSeePrivate ? post : throw NotFound(postId);
    }

    public async Task RequireCanSeeAuthorAsync(string viewerId, string authorId, CancellationToken ct)
    {
        if (IsSelf(viewerId, authorId))
        {
            return;
        }

        var relation = await _profiles.GetRelationAsync(viewerId, authorId, ct);
        if (!relation.CanSeePrivate)
        {
            throw new WineMatchException(ErrorCodes.PostsPrivate, $"{viewerId} does not follow {authorId}.", StatusCodes.Status403Forbidden);
        }
    }

    private static bool IsSelf(string viewerId, string authorId)
    {
        return string.Equals(viewerId, authorId, StringComparison.Ordinal);
    }

    private static WineMatchException NotFound(Guid postId)
    {
        return new WineMatchException(ErrorCodes.PostNotFound, $"No visible post {postId}.", StatusCodes.Status404NotFound);
    }
}
