using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class PostLikeSubService : IPostLikeSubService
{
    private readonly IPostLikeRepository _likes;

    public PostLikeSubService(IPostLikeRepository likes)
    {
        _likes = likes;
    }

    public Task<bool> LikeAsync(Guid postId, string userId, DateTimeOffset now, CancellationToken ct)
    {
        return _likes.TryAddAsync(PostLike.Create(postId, userId, now), ct);
    }

    public Task<bool> UnlikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        return _likes.DeleteAsync(postId, userId, ct);
    }

    public async Task<LikeState> StateAsync(Guid postId, bool liked, CancellationToken ct)
    {
        return new LikeState(liked, await _likes.CountAsync(postId, ct));
    }
}
