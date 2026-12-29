using Microsoft.AspNetCore.Mvc;
using WineMatch.Social.Models;
using WineMatch.Social.Services.INT;

namespace WineMatch.Social.Controllers;

/// <summary>Posts, called by the gateway with the user ids of the session.</summary>
[ApiController]
[Route("internal/social")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalPostsController : ControllerBase
{
    private readonly IPostService _posts;
    private readonly IPostInteractionService _interactions;

    public InternalPostsController(IPostService posts, IPostInteractionService interactions)
    {
        _posts = posts;
        _interactions = interactions;
    }

    [HttpPost("users/{userId}/posts")]
    public Task<PostView> Create(string userId, CreatePostRequest request, CancellationToken ct)
    {
        return _posts.CreateAsync(userId, request, ct);
    }

    [HttpGet("users/{ownerId}/posts")]
    public Task<PostPage> ListByAuthor(string ownerId, [FromQuery] string viewerId, [FromQuery] DateTimeOffset? beforeAt, [FromQuery] Guid? beforeId, [FromQuery] int? limit, CancellationToken ct)
    {
        return _posts.ListByAuthorAsync(ownerId, viewerId, PostCursor.Create(beforeAt, beforeId), limit, ct);
    }

    [HttpGet("users/{userId}/feed")]
    public Task<PostPage> Feed(string userId, [FromQuery] DateTimeOffset? beforeAt, [FromQuery] Guid? beforeId, [FromQuery] int? limit, CancellationToken ct)
    {
        return _posts.ListFeedAsync(userId, PostCursor.Create(beforeAt, beforeId), limit, ct);
    }

    [HttpDelete("users/{userId}/posts/{postId:guid}")]
    public async Task<IActionResult> Delete(string userId, Guid postId, CancellationToken ct)
    {
        await _posts.DeleteAsync(postId, userId, ct);
        return NoContent();
    }

    [HttpGet("posts/{postId:guid}")]
    public Task<PostView> Get(Guid postId, [FromQuery] string viewerId, CancellationToken ct)
    {
        return _posts.GetAsync(postId, viewerId, ct);
    }

    [HttpDelete("posts/{postId:guid}/tags/{userId}")]
    public async Task<IActionResult> Untag(Guid postId, string userId, CancellationToken ct)
    {
        await _posts.UntagAsync(postId, userId, ct);
        return NoContent();
    }

    [HttpPut("posts/{postId:guid}/likes/{userId}")]
    public Task<LikeState> Like(Guid postId, string userId, CancellationToken ct)
    {
        return _interactions.LikeAsync(postId, userId, ct);
    }

    [HttpDelete("posts/{postId:guid}/likes/{userId}")]
    public Task<LikeState> Unlike(Guid postId, string userId, CancellationToken ct)
    {
        return _interactions.UnlikeAsync(postId, userId, ct);
    }

    [HttpGet("posts/{postId:guid}/comments")]
    public Task<CommentPage> ListComments(Guid postId, [FromQuery] string viewerId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _interactions.ListCommentsAsync(postId, viewerId, page, pageSize, ct);
    }

    [HttpGet("posts/{postId:guid}/comments/{commentId:guid}")]
    public Task<CommentView> GetComment(Guid postId, Guid commentId, [FromQuery] string viewerId, CancellationToken ct)
    {
        return _interactions.GetCommentAsync(postId, commentId, viewerId, ct);
    }

    [HttpPost("posts/{postId:guid}/comments")]
    public Task<CommentView> AddComment(Guid postId, [FromQuery] string userId, AddCommentRequest request, CancellationToken ct)
    {
        return _interactions.AddCommentAsync(postId, userId, request, ct);
    }

    [HttpDelete("posts/{postId:guid}/comments/{commentId:guid}")]
    public async Task<IActionResult> DeleteComment(Guid postId, Guid commentId, [FromQuery] string userId, CancellationToken ct)
    {
        await _interactions.DeleteCommentAsync(postId, commentId, userId, ct);
        return NoContent();
    }
}
