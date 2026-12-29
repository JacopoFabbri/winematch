using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Social;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Posts in memory; who sees a post follows the rules of Social through the follows of the profiles fake.</summary>
public sealed class FakeSocialClient : ISocialClient
{
    private readonly FakeProfilesClient _profiles;
    private readonly List<PostDto> _posts = [];
    private readonly List<CommentDto> _comments = [];

    public FakeSocialClient(FakeProfilesClient profiles)
    {
        _profiles = profiles;
    }

    public Task<PostDto> CreatePostAsync(string userId, CreatePostDto request, CancellationToken ct)
    {
        if (request.DrinkId == Guid.Empty)
        {
            throw new WineMatchException(ErrorCodes.DrinkNotFound, "missing", StatusCodes.Status404NotFound);
        }

        var post = new PostDto(request.Id, userId, request.DrinkId, DrinkCategory.Wine, "Barolo", "Cantina", request.Vintage, request.Score, request.Text, request.Place, request.TaggedUserIds ?? [], request.PhotoWidth, request.PhotoHeight, 0, 0, false, DateTimeOffset.UtcNow);
        lock (_posts)
        {
            _posts.Add(post);
        }

        return Task.FromResult(post);
    }

    public Task<PostDto> GetPostAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        lock (_posts)
        {
            var post = _posts.Find(p => p.Id == postId);
            if (post is null || (!_profiles.CanSee(viewerId, post.AuthorId) && !post.TaggedUserIds.Contains(viewerId)))
            {
                throw new WineMatchException(ErrorCodes.PostNotFound, "missing", StatusCodes.Status404NotFound);
            }

            return Task.FromResult(post);
        }
    }

    public Task UntagAsync(Guid postId, string userId, CancellationToken ct)
    {
        lock (_posts)
        {
            var index = _posts.FindIndex(p => p.Id == postId);
            if (index >= 0)
            {
                _posts[index] = _posts[index] with { TaggedUserIds = _posts[index].TaggedUserIds.Where(u => u != userId).ToList() };
            }
        }

        return Task.CompletedTask;
    }

    public Task DeletePostAsync(string userId, Guid postId, CancellationToken ct)
    {
        lock (_posts)
        {
            if (_posts.RemoveAll(p => p.Id == postId && p.AuthorId == userId) == 0)
            {
                throw new WineMatchException(ErrorCodes.PostNotFound, "missing", StatusCodes.Status404NotFound);
            }
        }

        return Task.CompletedTask;
    }

    public Task<PostPageDto> ListPostsAsync(string ownerId, string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        if (!_profiles.CanSee(viewerId, ownerId))
        {
            throw new WineMatchException(ErrorCodes.PostsPrivate, "private", StatusCodes.Status403Forbidden);
        }

        lock (_posts)
        {
            return Task.FromResult(new PostPageDto(_posts.Where(p => p.AuthorId == ownerId).ToList(), null));
        }
    }

    public Task<PostPageDto> FeedAsync(string userId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        lock (_posts)
        {
            return Task.FromResult(new PostPageDto(_posts.Where(p => _profiles.CanSee(userId, p.AuthorId)).ToList(), null));
        }
    }

    public async Task<PostLikeStateDto> LikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        await GetPostAsync(postId, userId, ct);
        return new PostLikeStateDto(true, 1);
    }

    public async Task<PostLikeStateDto> UnlikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        await GetPostAsync(postId, userId, ct);
        return new PostLikeStateDto(false, 0);
    }

    public async Task<CommentPageDto> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        await GetPostAsync(postId, viewerId, ct);
        lock (_comments)
        {
            var items = _comments.Where(c => c.PostId == postId).ToList();
            return new CommentPageDto(items, 1, 20, items.Count);
        }
    }

    public async Task<CommentDto> GetCommentAsync(Guid postId, Guid commentId, string viewerId, CancellationToken ct)
    {
        await GetPostAsync(postId, viewerId, ct);
        lock (_comments)
        {
            return _comments.Find(c => c.Id == commentId && c.PostId == postId)
                ?? throw new WineMatchException(ErrorCodes.CommentNotFound, "missing", StatusCodes.Status404NotFound);
        }
    }

    public async Task<CommentDto> AddCommentAsync(Guid postId, string userId, AddCommentDto request, CancellationToken ct)
    {
        await GetPostAsync(postId, userId, ct);
        var comment = new CommentDto(request.Id, postId, userId, request.Text ?? string.Empty, DateTimeOffset.UtcNow);
        lock (_comments)
        {
            _comments.Add(comment);
        }

        return comment;
    }

    public Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct)
    {
        lock (_comments)
        {
            _comments.RemoveAll(c => c.Id == commentId);
        }

        return Task.CompletedTask;
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>The post ids the next deletion reports, so a test can check that their files go too.</summary>
    public List<Guid> DeletedPostIds { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task<SocialUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.FromResult(new SocialUserDataDto([.. DeletedPostIds]));
    }
}
