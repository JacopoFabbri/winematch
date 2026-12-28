using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Follow requests and lists; called by the gateway (user ids from the session) and by Social.</summary>
[ApiController]
[Route("internal/follows")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalFollowsController : ControllerBase
{
    private readonly IFollowService _follows;

    public InternalFollowsController(IFollowService follows)
    {
        _follows = follows;
    }

    [HttpPut("users/{followerId}/following/{followeeId}")]
    public Task<RelationView> Follow(string followerId, string followeeId, CancellationToken ct)
    {
        return _follows.RequestAsync(followerId, followeeId, ct);
    }

    [HttpDelete("users/{followerId}/following/{followeeId}")]
    public async Task<IActionResult> Unfollow(string followerId, string followeeId, CancellationToken ct)
    {
        await _follows.UnfollowAsync(followerId, followeeId, ct);
        return NoContent();
    }

    [HttpPost("users/{userId}/requests/{followerId}/accept")]
    public async Task<IActionResult> Accept(string userId, string followerId, CancellationToken ct)
    {
        await _follows.AcceptAsync(userId, followerId, ct);
        return NoContent();
    }

    [HttpDelete("users/{userId}/requests/{followerId}")]
    public async Task<IActionResult> Decline(string userId, string followerId, CancellationToken ct)
    {
        await _follows.DeclineAsync(userId, followerId, ct);
        return NoContent();
    }

    [HttpDelete("users/{userId}/followers/{followerId}")]
    public async Task<IActionResult> RemoveFollower(string userId, string followerId, CancellationToken ct)
    {
        await _follows.RemoveFollowerAsync(userId, followerId, ct);
        return NoContent();
    }

    [HttpGet("users/{userId}/requests")]
    public Task<FollowPage> ListRequests(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListRequestsAsync(userId, page, pageSize, ct);
    }

    [HttpGet("users/{userId}/followers")]
    public Task<FollowPage> ListFollowers(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListFollowersAsync(userId, page, pageSize, ct);
    }

    [HttpGet("users/{userId}/following")]
    public Task<FollowPage> ListFollowing(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListFollowingAsync(userId, page, pageSize, ct);
    }

    [HttpGet("users/{userId}/counts")]
    public Task<FollowCounts> Count(string userId, CancellationToken ct)
    {
        return _follows.CountAsync(userId, ct);
    }

    /// <summary>For the feed of Social: whose posts the user sees.</summary>
    [HttpGet("users/{userId}/following-ids")]
    public Task<UserIdList> ListFollowingIds(string userId, CancellationToken ct)
    {
        return _follows.ListFollowingIdsAsync(userId, ct);
    }

    /// <summary>Who the user can tag in a post.</summary>
    [HttpGet("users/{userId}/mutuals")]
    public Task<IReadOnlyList<FollowUser>> ListMutuals(string userId, CancellationToken ct)
    {
        return _follows.ListMutualsAsync(userId, ct);
    }

    [HttpGet("relation")]
    public Task<RelationView> GetRelation([FromQuery] string viewerId, [FromQuery] string ownerId, CancellationToken ct)
    {
        return _follows.GetRelationAsync(viewerId, ownerId, ct);
    }
}
