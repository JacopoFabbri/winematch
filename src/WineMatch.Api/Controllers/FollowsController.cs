using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Follow requests (every profile is private: a follow counts once accepted) and the caller's own lists. The lists of
/// other users are not exposed: their profile shows only the counts.
/// </summary>
[ApiController]
[Route("api/v1/follows")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class FollowsController : V1ControllerBase
{
    private readonly IProfilesClient _profiles;
    private readonly ISocialV1Mapper _mapper;

    public FollowsController(IProfilesClient profiles, ISocialV1Mapper mapper)
    {
        _profiles = profiles;
        _mapper = mapper;
    }

    [HttpPut("following/{userId}")]
    public async Task<RelationResult> Follow(string userId, CancellationToken ct)
    {
        return _mapper.ToRelation(await _profiles.FollowAsync(CurrentUserId, userId, ct));
    }

    /// <summary>Unfollows, or withdraws a request not answered yet.</summary>
    [HttpDelete("following/{userId}")]
    public async Task<IActionResult> Unfollow(string userId, CancellationToken ct)
    {
        await _profiles.UnfollowAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpGet("following")]
    public async Task<FollowPageResult> ListFollowing([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToFollowPage(await _profiles.ListFollowsAsync(CurrentUserId, "following", page, pageSize, ct));
    }

    [HttpGet("followers")]
    public async Task<FollowPageResult> ListFollowers([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToFollowPage(await _profiles.ListFollowsAsync(CurrentUserId, "followers", page, pageSize, ct));
    }

    [HttpDelete("followers/{userId}")]
    public async Task<IActionResult> RemoveFollower(string userId, CancellationToken ct)
    {
        await _profiles.RemoveFollowerAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpGet("requests")]
    public async Task<FollowPageResult> ListRequests([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToFollowPage(await _profiles.ListFollowsAsync(CurrentUserId, "requests", page, pageSize, ct));
    }

    [HttpPost("requests/{userId}/accept")]
    public async Task<IActionResult> Accept(string userId, CancellationToken ct)
    {
        await _profiles.AcceptFollowAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpDelete("requests/{userId}")]
    public async Task<IActionResult> Decline(string userId, CancellationToken ct)
    {
        await _profiles.DeclineFollowAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    /// <summary>Who the caller can tag in a post: the users they follow and who follow them back.</summary>
    [HttpGet("mutuals")]
    public async Task<IReadOnlyList<FollowUserResult>> ListMutuals(CancellationToken ct)
    {
        var mutuals = await _profiles.ListMutualsAsync(CurrentUserId, ct);
        return mutuals.Select(_mapper.ToFollowUser).ToList();
    }
}
