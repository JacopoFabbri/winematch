using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;
using WineMatch.Infra.Storage;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Services.IMPL;

public sealed class PostViewService : IPostViewService
{
    private readonly ISocialClient _social;
    private readonly IProfilesClient _profiles;
    private readonly IPostUploadReaderSubService _uploads;
    private readonly IPhotoSubService _photos;
    private readonly IPhotoAccessSubService _access;
    private readonly IDisplayNameSubService _names;
    private readonly ISocialV1Mapper _mapper;
    private readonly TimeProvider _time;

    public PostViewService(
        ISocialClient social,
        IProfilesClient profiles,
        IPostUploadReaderSubService uploads,
        IPhotoSubService photos,
        IPhotoAccessSubService access,
        IDisplayNameSubService names,
        ISocialV1Mapper mapper,
        TimeProvider time)
    {
        _social = social;
        _profiles = profiles;
        _uploads = uploads;
        _photos = photos;
        _access = access;
        _names = names;
        _mapper = mapper;
        _time = time;
    }

    public async Task<PostResult> CreateAsync(string userId, string? contentType, Stream body, CancellationToken ct)
    {
        var upload = await _uploads.ReadAsync(contentType, body, ct);
        var postId = Guid.CreateVersion7(_time.GetUtcNow());
        var stored = await _photos.StorePostPhotoAsync(postId, upload.Photo, ct);
        PostDto post;
        try
        {
            post = await _social.CreatePostAsync(userId, _mapper.ToCreatePost(postId, upload.Post, stored), ct);
        }
        catch
        {
            await _photos.DeleteAsync(stored.Keys, CancellationToken.None);
            throw;
        }

        var results = await ToResultsAsync([post], userId, ct);
        return results[0];
    }

    public async Task<PostResult> GetAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        var results = await ToResultsAsync([await _social.GetPostAsync(postId, viewerId, ct)], viewerId, ct);
        return results[0];
    }

    public async Task DeleteAsync(Guid postId, string userId, CancellationToken ct)
    {
        await _social.DeletePostAsync(userId, postId, ct);
        await _photos.DeleteAsync([PhotoLimits.PostKey(postId)], ct);
    }

    public async Task<PostPageResult> ListAsync(string ownerId, string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        return await ToPageAsync(await _social.ListPostsAsync(ownerId, viewerId, beforeAt, beforeId, limit, ct), viewerId, ct);
    }

    public async Task<PostPageResult> FeedAsync(string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        return await ToPageAsync(await _social.FeedAsync(viewerId, beforeAt, beforeId, limit, ct), viewerId, ct);
    }

    public async Task<PostLikeResult> LikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        return _mapper.ToLike(await _social.LikeAsync(postId, userId, ct));
    }

    public async Task<PostLikeResult> UnlikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        return _mapper.ToLike(await _social.UnlikeAsync(postId, userId, ct));
    }

    public async Task UntagAsync(Guid postId, string userId, CancellationToken ct)
    {
        await _social.UntagAsync(postId, userId, ct);
        _access.ForgetPost(userId, postId);
    }

    public async Task<CommentPageResult> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        var post = await _social.GetPostAsync(postId, viewerId, ct);
        var comments = await _social.ListCommentsAsync(postId, viewerId, page, pageSize, ct);
        var authors = new List<string>(comments.Items.Count);
        foreach (var comment in comments.Items)
        {
            authors.Add(comment.AuthorId);
        }

        var names = await _names.GetAsync(authors, ct);
        var items = new List<CommentResult>(comments.Items.Count);
        foreach (var comment in comments.Items)
        {
            items.Add(_mapper.ToComment(comment, names, viewerId, post.AuthorId));
        }

        return new CommentPageResult(items, comments.Page, comments.PageSize, comments.Total);
    }

    public async Task<CommentResult> AddCommentAsync(Guid postId, string userId, AddCommentV1Request request, CancellationToken ct)
    {
        var comment = await _social.AddCommentAsync(postId, userId, new AddCommentDto(Guid.CreateVersion7(_time.GetUtcNow()), request.Text), ct);
        var names = await _names.GetAsync([userId], ct);
        // The author of the comment may always delete it.
        return _mapper.ToComment(comment, names, userId, userId);
    }

    public Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct)
    {
        return _social.DeleteCommentAsync(postId, commentId, userId, ct);
    }

    public async Task<StoredFile> OpenPhotoAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        await _access.RequirePostAsync(viewerId, postId, ct);
        return await _photos.OpenAsync(PhotoLimits.PostKey(postId), ct)
            ?? throw new WineMatchException(ErrorCodes.PostNotFound, $"No photo file for post {postId}.", StatusCodes.Status404NotFound);
    }

    private async Task<PostPageResult> ToPageAsync(PostPageDto page, string viewerId, CancellationToken ct)
    {
        var items = await ToResultsAsync(page.Items, viewerId, ct);
        var next = page.Next is { } n ? new PostCursorResult(n.At, n.Id) : null;
        return new PostPageResult(items, next);
    }

    /// <summary>
    /// Names of authors and tagged users in one batch; the avatar of each author (who sees a post follows its
    /// author, or is the author, or a tagged mutual friend).
    /// </summary>
    private async Task<IReadOnlyList<PostResult>> ToResultsAsync(IReadOnlyList<PostDto> posts, string viewerId, CancellationToken ct)
    {
        var users = new HashSet<string>(StringComparer.Ordinal);
        var authors = new HashSet<string>(StringComparer.Ordinal);
        foreach (var post in posts)
        {
            users.Add(post.AuthorId);
            authors.Add(post.AuthorId);
            users.UnionWith(post.TaggedUserIds);
        }

        var names = await _names.GetAsync(users, ct);
        var avatars = new Dictionary<string, string?>(StringComparer.Ordinal);
        foreach (var author in authors)
        {
            avatars[author] = _mapper.AvatarUrl(author, await _profiles.ListPhotosAsync(author, ct));
        }

        var results = new List<PostResult>(posts.Count);
        foreach (var post in posts)
        {
            results.Add(_mapper.ToPost(post, names, avatars, viewerId));
        }

        return results;
    }
}
