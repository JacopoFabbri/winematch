using Microsoft.AspNetCore.Mvc;
using WineMatch.Events.Models;
using WineMatch.Events.Services.INT;

namespace WineMatch.Events.Controllers;

[ApiController]
[Route("internal/events/events/{eventId:guid}/comments")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalEventCommentsController : ControllerBase
{
    private readonly IEventCommentService _comments;

    public InternalEventCommentsController(IEventCommentService comments)
    {
        _comments = comments;
    }

    [HttpGet]
    public Task<CommentPage> List(Guid eventId, [FromQuery] string viewerId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _comments.ListAsync(eventId, viewerId, page, pageSize, ct);
    }

    [HttpGet("{commentId:guid}")]
    public Task<CommentView> Get(Guid eventId, Guid commentId, [FromQuery] string viewerId, CancellationToken ct)
    {
        return _comments.GetAsync(eventId, commentId, viewerId, ct);
    }

    [HttpPost]
    public Task<CommentView> Add(Guid eventId, [FromQuery] string userId, AddCommentRequest request, CancellationToken ct)
    {
        return _comments.AddAsync(eventId, userId, request, ct);
    }

    [HttpDelete("{commentId:guid}")]
    public async Task<IActionResult> Delete(Guid eventId, Guid commentId, [FromQuery] string userId, CancellationToken ct)
    {
        await _comments.DeleteAsync(eventId, commentId, userId, ct);
        return NoContent();
    }
}
