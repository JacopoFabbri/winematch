using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>Likes to taste cards: given by the caller, and the ones the caller received.</summary>
[ApiController]
[Route("api/v1/likes")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class LikesController : V1ControllerBase
{
    private readonly IPoolViewService _pool;
    private readonly IDiscoveryClient _discovery;

    public LikesController(IPoolViewService pool, IDiscoveryClient discovery)
    {
        _pool = pool;
        _discovery = discovery;
    }

    [HttpGet("received")]
    public Task<ReceivedLikePageResult> ListReceived([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _pool.ListReceivedLikesAsync(CurrentUserId, page, pageSize, ct);
    }

    [HttpPut("{userId}")]
    public async Task<IActionResult> Like(string userId, CancellationToken ct)
    {
        await _discovery.LikeAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> Unlike(string userId, CancellationToken ct)
    {
        await _discovery.UnlikeAsync(CurrentUserId, userId, ct);
        return NoContent();
    }
}
