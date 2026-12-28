using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class UserDataSubService : IUserDataSubService
{
    private readonly IPostRepository _posts;
    private readonly IPostLikeRepository _likes;
    private readonly IPostCommentRepository _comments;

    public UserDataSubService(IPostRepository posts, IPostLikeRepository likes, IPostCommentRepository comments)
    {
        _posts = posts;
        _likes = likes;
        _comments = comments;
    }

    public async Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct)
    {
        var likes = await _likes.DeleteUserAsync(userId, ct);
        var comments = await _comments.DeleteUserAsync(userId, ct);
        var posts = await _posts.DeleteUserAsync(userId, ct);
        return new UserDataDeletion(posts.Posts, posts.Tags, likes, comments, posts.PostIds);
    }
}
