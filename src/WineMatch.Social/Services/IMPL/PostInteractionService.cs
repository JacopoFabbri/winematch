using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.Services.IMPL;

public sealed class PostInteractionService : IPostInteractionService
{
    private readonly IPostAccessSubService _access;
    private readonly IPostLikeSubService _likes;
    private readonly IPostCommentSubService _comments;
    private readonly IBlockedUsersSubService _blocked;
    private readonly ISocialEventsSubService _events;
    private readonly TimeProvider _time;

    public PostInteractionService(
        IPostAccessSubService access,
        IPostLikeSubService likes,
        IPostCommentSubService comments,
        IBlockedUsersSubService blocked,
        ISocialEventsSubService events,
        TimeProvider time)
    {
        _access = access;
        _likes = likes;
        _comments = comments;
        _blocked = blocked;
        _events = events;
        _time = time;
    }

    public async Task<LikeState> LikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var post = await _access.RequireVisibleAsync(postId, userId, ct);
        if (await _likes.LikeAsync(postId, userId, now, ct))
        {
            await _events.LikedAsync(post, userId, now, ct);
        }

        return await _likes.StateAsync(postId, true, ct);
    }

    public async Task<LikeState> UnlikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        var post = await _access.RequireVisibleAsync(postId, userId, ct);
        if (await _likes.UnlikeAsync(postId, userId, ct))
        {
            await _events.UnlikedAsync(post, userId, _time.GetUtcNow(), ct);
        }

        return await _likes.StateAsync(postId, false, ct);
    }

    public async Task<CommentPage> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        await _access.RequireVisibleAsync(postId, viewerId, ct);
        return await _comments.ListAsync(postId, await _blocked.ListAsync(viewerId, ct), PageRequest.Create(page, pageSize), ct);
    }

    public async Task<CommentView> GetCommentAsync(Guid postId, Guid commentId, string viewerId, CancellationToken ct)
    {
        await _access.RequireVisibleAsync(postId, viewerId, ct);
        return PostComment.ToView(await _comments.GetAsync(postId, commentId, ct));
    }

    public async Task<CommentView> AddCommentAsync(Guid postId, string userId, AddCommentRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var post = await _access.RequireVisibleAsync(postId, userId, ct);
        var created = await _comments.AddAsync(post, userId, request, now, ct);
        if (created.IsNew)
        {
            await _events.CommentedAsync(post, created.Comment, now, ct);
        }

        return PostComment.ToView(created.Comment);
    }

    public async Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct)
    {
        var comment = await _comments.GetAsync(postId, commentId, ct);
        if (!comment.IsBy(userId))
        {
            _comments.RequirePostAuthor(await _access.RequireVisibleAsync(postId, userId, ct), comment, userId);
        }

        await _comments.DeleteAsync(comment, ct);
    }
}
