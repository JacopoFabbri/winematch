using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Social;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Api.Clients.IMPL;

public sealed class SocialClient : DownstreamClient, ISocialClient
{
    private const string Base = "internal/social/";

    public SocialClient(HttpClient http) : base(http)
    {
    }

    public Task<PostDto> CreatePostAsync(string userId, CreatePostDto request, CancellationToken ct)
    {
        return PostAsync<CreatePostDto, PostDto>(User(userId) + "/posts", request, ct);
    }

    public Task<PostDto> GetPostAsync(Guid postId, string viewerId, CancellationToken ct)
    {
        return GetAsync<PostDto>(Post(postId) + "?viewerId=" + Uri.EscapeDataString(viewerId), ct);
    }

    public Task DeletePostAsync(string userId, Guid postId, CancellationToken ct)
    {
        return DeleteAsync(User(userId) + "/posts/" + postId.ToString("D"), ct);
    }

    public Task UntagAsync(Guid postId, string userId, CancellationToken ct)
    {
        return DeleteAsync(Post(postId) + "/tags/" + Uri.EscapeDataString(userId), ct);
    }

    public Task<PostPageDto> ListPostsAsync(string ownerId, string viewerId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        return GetAsync<PostPageDto>(User(ownerId) + "/posts?viewerId=" + Uri.EscapeDataString(viewerId) + Cursor(beforeAt, beforeId, limit), ct);
    }

    public Task<PostPageDto> FeedAsync(string userId, DateTimeOffset? beforeAt, Guid? beforeId, int? limit, CancellationToken ct)
    {
        return GetAsync<PostPageDto>(User(userId) + "/feed?" + Cursor(beforeAt, beforeId, limit).TrimStart('&'), ct);
    }

    public Task<PostLikeStateDto> LikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        return PutAsync<object?, PostLikeStateDto>(Like(postId, userId), null, ct);
    }

    public Task<PostLikeStateDto> UnlikeAsync(Guid postId, string userId, CancellationToken ct)
    {
        return DeleteAsync<PostLikeStateDto>(Like(postId, userId), ct);
    }

    public Task<CommentPageDto> ListCommentsAsync(Guid postId, string viewerId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = "?viewerId=" + Uri.EscapeDataString(viewerId);
        if (page is { } p)
        {
            query += "&page=" + p.ToString(CultureInfo.InvariantCulture);
        }

        if (pageSize is { } size)
        {
            query += "&pageSize=" + size.ToString(CultureInfo.InvariantCulture);
        }

        return GetAsync<CommentPageDto>(Post(postId) + "/comments" + query, ct);
    }

    public Task<CommentDto> GetCommentAsync(Guid postId, Guid commentId, string viewerId, CancellationToken ct)
    {
        return GetAsync<CommentDto>(Post(postId) + "/comments/" + commentId.ToString("D") + "?viewerId=" + Uri.EscapeDataString(viewerId), ct);
    }

    public Task<CommentDto> AddCommentAsync(Guid postId, string userId, AddCommentDto request, CancellationToken ct)
    {
        return PostAsync<AddCommentDto, CommentDto>(Post(postId) + "/comments?userId=" + Uri.EscapeDataString(userId), request, ct);
    }

    public Task DeleteCommentAsync(Guid postId, Guid commentId, string userId, CancellationToken ct)
    {
        return DeleteAsync(Post(postId) + "/comments/" + commentId.ToString("D") + "?userId=" + Uri.EscapeDataString(userId), ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/social/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task<SocialUserDataDto> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync<SocialUserDataDto>(User(userId) + "/data", ct);
    }

    private static string User(string userId)
    {
        return Base + "users/" + Uri.EscapeDataString(userId);
    }

    private static string Post(Guid postId)
    {
        return Base + "posts/" + postId.ToString("D");
    }

    private static string Like(Guid postId, string userId)
    {
        return Post(postId) + "/likes/" + Uri.EscapeDataString(userId);
    }

    private static string Cursor(DateTimeOffset? beforeAt, Guid? beforeId, int? limit)
    {
        var query = string.Empty;
        if (beforeAt is { } at && beforeId is { } id)
        {
            query += "&beforeAt=" + Uri.EscapeDataString(at.ToUniversalTime().ToString("O", CultureInfo.InvariantCulture)) + "&beforeId=" + id.ToString("D");
        }

        if (limit is { } l)
        {
            query += "&limit=" + l.ToString(CultureInfo.InvariantCulture);
        }

        return query;
    }
}
