using WineMatch.ServiceDefaults.Errors;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostStoreSubService : IPostStoreSubService
{
    private readonly IPostRepository _posts;

    public PostStoreSubService(IPostRepository posts)
    {
        _posts = posts;
    }

    public async Task<CreatedPost> CreateAsync(string authorId, PostDraft draft, DrinkRef drink, DateTimeOffset now, CancellationToken ct)
    {
        var post = Post.Create(authorId, draft, drink, now);
        if (await _posts.TryAddAsync(post, draft.TaggedUserIds, ct))
        {
            return new CreatedPost(post, draft.TaggedUserIds, true);
        }

        var existing = await _posts.GetAsync(draft.Id, ct);
        if (existing is null || !string.Equals(existing.AuthorId, authorId, StringComparison.Ordinal))
        {
            throw NotFound(draft.Id);
        }

        return new CreatedPost(existing, [], false);
    }

    public Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct)
    {
        return _posts.ListByAuthorAsync(authorId, before, limit, ct);
    }

    public async Task<PostView> ToViewAsync(Post post, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        var views = await ToViewsAsync([post], viewerId, hiddenUserIds, ct);
        return views[0];
    }

    public async Task<PostPage> ToPageAsync(IReadOnlyList<Post> posts, int limit, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        var views = await ToViewsAsync(posts, viewerId, hiddenUserIds, ct);
        var next = posts.Count == limit ? PostCursor.From(posts[^1]) : null;
        return new PostPage(views, next);
    }

    public async Task<Post?> UntagAsync(Guid postId, string userId, CancellationToken ct)
    {
        return await _posts.RemoveTagAsync(postId, userId, ct) ? await _posts.GetAsync(postId, ct) : null;
    }

    public async Task<Guid> DeleteAsync(Guid postId, string authorId, CancellationToken ct)
    {
        var post = await _posts.GetAsync(postId, ct);
        if (post is null || !await _posts.DeleteAsync(postId, authorId, ct))
        {
            throw NotFound(postId);
        }

        return post.DrinkId;
    }

    private async Task<IReadOnlyList<PostView>> ToViewsAsync(IReadOnlyList<Post> posts, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        if (posts.Count == 0)
        {
            return [];
        }

        var ids = posts.Select(IdOf).ToList();
        var tags = await _posts.ListTagsAsync(ids, hiddenUserIds, ct);
        var stats = (await _posts.ListStatsAsync(ids, viewerId, hiddenUserIds, ct)).ToDictionary(PostIdOf);
        var tagsByPost = new Dictionary<Guid, List<string>>();
        foreach (var tag in tags)
        {
            if (!tagsByPost.TryGetValue(tag.PostId, out var list))
            {
                list = [];
                tagsByPost[tag.PostId] = list;
            }

            list.Add(tag.UserId);
        }

        var views = new List<PostView>(posts.Count);
        foreach (var post in posts)
        {
            views.Add(PostView.Create(post, tagsByPost.GetValueOrDefault(post.Id) ?? [], stats.GetValueOrDefault(post.Id)));
        }

        return views;
    }

    private static Guid IdOf(Post post)
    {
        return post.Id;
    }

    private static Guid PostIdOf(PostStats stats)
    {
        return stats.PostId;
    }

    private static WineMatchException NotFound(Guid postId)
    {
        return new WineMatchException(ErrorCodes.PostNotFound, $"No post {postId} of this user.", StatusCodes.Status404NotFound);
    }
}
