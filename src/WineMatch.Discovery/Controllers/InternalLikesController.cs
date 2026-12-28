using Microsoft.AspNetCore.Mvc;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;

namespace WineMatch.Discovery.Controllers;

/// <summary>Likes to taste cards; <c>userId</c> is the one who likes (or who received, for the list).</summary>
[ApiController]
[Route("internal/discovery/users/{userId}/likes")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalLikesController : ControllerBase
{
    private readonly ILikeService _likes;

    public InternalLikesController(ILikeService likes)
    {
        _likes = likes;
    }

    [HttpGet("received")]
    public Task<ReceivedLikePage> ListReceived(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _likes.ListReceivedAsync(userId, page, pageSize, ct);
    }

    [HttpGet("{targetId}")]
    public Task<LikeState> GetState(string userId, string targetId, CancellationToken ct)
    {
        return _likes.GetStateAsync(userId, targetId, ct);
    }

    [HttpPut("{targetId}")]
    public async Task<NoContentResult> Like(string userId, string targetId, CancellationToken ct)
    {
        await _likes.LikeAsync(userId, targetId, ct);
        return NoContent();
    }

    [HttpDelete("{targetId}")]
    public async Task<NoContentResult> Unlike(string userId, string targetId, CancellationToken ct)
    {
        await _likes.UnlikeAsync(userId, targetId, ct);
        return NoContent();
    }
}
