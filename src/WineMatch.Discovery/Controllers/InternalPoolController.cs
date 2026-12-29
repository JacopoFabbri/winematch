using Microsoft.AspNetCore.Mvc;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;

namespace WineMatch.Discovery.Controllers;

/// <summary>Called by the gateway only, with the user id taken from the session (never from the browser).</summary>
[ApiController]
[Route("internal/discovery/users/{userId}")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalPoolController : ControllerBase
{
    private readonly IPoolService _pool;

    public InternalPoolController(IPoolService pool)
    {
        _pool = pool;
    }

    [HttpGet("pool")]
    public Task<PoolPage> GetPool(string userId, int? limit, CancellationToken ct)
    {
        return _pool.GetPoolAsync(userId, limit, ct);
    }

    [HttpPost("affinities")]
    public Task<IReadOnlyList<UserAffinity>> GetAffinities(string userId, AffinityRequest request, CancellationToken ct)
    {
        return _pool.GetAffinitiesAsync(userId, request, ct);
    }

    [HttpPost("seen")]
    public async Task<NoContentResult> MarkSeen(string userId, MarkSeenRequest request, CancellationToken ct)
    {
        await _pool.MarkSeenAsync(userId, request, ct);
        return NoContent();
    }

    [HttpGet("settings")]
    public Task<PoolSettingsView> GetSettings(string userId, CancellationToken ct)
    {
        return _pool.GetSettingsAsync(userId, ct);
    }

    [HttpPut("settings")]
    public Task<PoolSettingsView> SaveSettings(string userId, SavePoolSettingsRequest request, CancellationToken ct)
    {
        return _pool.SaveSettingsAsync(userId, request, ct);
    }

    [HttpDelete("data")]
    public Task<UserDataDeletion> DeleteUserData(string userId, CancellationToken ct)
    {
        return _pool.DeleteUserDataAsync(userId, ct);
    }
}
