using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using WineMatch.Api.Models.Photos;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Security;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>Tasting posts: create (multipart with the photo), feed, profile lists, likes and comments.</summary>
[ApiController]
[Route("api/v1")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class PostsController : V1ControllerBase
{
    private const long UploadRequestLimit = PhotoLimits.MaxBytes + (128 * 1024);
    private const string Me = "me";
    private const string ImmutableCache = "private, max-age=31536000, immutable";

    private readonly IPostViewService _posts;

    public PostsController(IPostViewService posts)
    {
        _posts = posts;
    }

    [HttpPost("posts")]
    [EnableRateLimiting(RateLimitPolicies.Upload)]
    [DisableFormValueModelBinding]
    [RequestSizeLimit(UploadRequestLimit)]
    public Task<PostResult> Create(CancellationToken ct)
    {
        return _posts.CreateAsync(CurrentUserId, Request.ContentType, Request.Body, ct);
    }

    [HttpGet("feed")]
    public Task<PostPageResult> Feed([FromQuery] DateTimeOffset? beforeAt, [FromQuery] Guid? beforeId, [FromQuery] int? limit, CancellationToken ct)
    {
        return _posts.FeedAsync(CurrentUserId, beforeAt, beforeId, limit, ct);
    }

    [HttpGet("profiles/{userId}/posts")]
    public Task<PostPageResult> ListByProfile(string userId, [FromQuery] DateTimeOffset? beforeAt, [FromQuery] Guid? beforeId, [FromQuery] int? limit, CancellationToken ct)
    {
        var owner = string.Equals(userId, Me, StringComparison.Ordinal) ? CurrentUserId : userId;
        return _posts.ListAsync(owner, CurrentUserId, beforeAt, beforeId, limit, ct);
    }

    [HttpGet("posts/{postId:guid}")]
    public Task<PostResult> Get(Guid postId, CancellationToken ct)
    {
        return _posts.GetAsync(postId, CurrentUserId, ct);
    }

    [HttpDelete("posts/{postId:guid}")]
    public async Task<IActionResult> Delete(Guid postId, CancellationToken ct)
    {
        await _posts.DeleteAsync(postId, CurrentUserId, ct);
        return NoContent();
    }

    [HttpGet("posts/{postId:guid}/photo")]
    public async Task<IActionResult> GetPhoto(Guid postId, CancellationToken ct)
    {
        var file = await _posts.OpenPhotoAsync(postId, CurrentUserId, ct);
        Response.Headers.CacheControl = ImmutableCache;
        return File(file.Content, file.ContentType);
    }

    /// <summary>The caller takes themselves off a post they are tagged in.</summary>
    [HttpDelete("posts/{postId:guid}/tags/me")]
    public async Task<IActionResult> Untag(Guid postId, CancellationToken ct)
    {
        await _posts.UntagAsync(postId, CurrentUserId, ct);
        return NoContent();
    }

    [HttpPut("posts/{postId:guid}/like")]
    public Task<PostLikeResult> Like(Guid postId, CancellationToken ct)
    {
        return _posts.LikeAsync(postId, CurrentUserId, ct);
    }

    [HttpDelete("posts/{postId:guid}/like")]
    public Task<PostLikeResult> Unlike(Guid postId, CancellationToken ct)
    {
        return _posts.UnlikeAsync(postId, CurrentUserId, ct);
    }

    [HttpGet("posts/{postId:guid}/comments")]
    public Task<CommentPageResult> ListComments(Guid postId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _posts.ListCommentsAsync(postId, CurrentUserId, page, pageSize, ct);
    }

    [HttpPost("posts/{postId:guid}/comments")]
    public Task<CommentResult> AddComment(Guid postId, AddCommentV1Request request, CancellationToken ct)
    {
        return _posts.AddCommentAsync(postId, CurrentUserId, request, ct);
    }

    [HttpDelete("posts/{postId:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(Guid postId, Guid commentId, CancellationToken ct)
    {
        await _posts.DeleteCommentAsync(postId, commentId, CurrentUserId, ct);
        return NoContent();
    }
}
