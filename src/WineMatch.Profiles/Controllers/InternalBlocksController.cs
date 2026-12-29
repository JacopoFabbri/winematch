using Microsoft.AspNetCore.Mvc;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;

namespace WineMatch.Profiles.Controllers;

/// <summary>Blocks between users; called by the gateway with the user id of the session.</summary>
[ApiController]
[Route("internal/blocks")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalBlocksController : ControllerBase
{
    private readonly IBlockService _blocks;

    public InternalBlocksController(IBlockService blocks)
    {
        _blocks = blocks;
    }

    [HttpPut("users/{blockerId}/blocked/{blockedId}")]
    public async Task<IActionResult> Block(string blockerId, string blockedId, CancellationToken ct)
    {
        await _blocks.BlockAsync(blockerId, blockedId, ct);
        return NoContent();
    }

    [HttpDelete("users/{blockerId}/blocked/{blockedId}")]
    public async Task<IActionResult> Unblock(string blockerId, string blockedId, CancellationToken ct)
    {
        await _blocks.UnblockAsync(blockerId, blockedId, ct);
        return NoContent();
    }

    [HttpGet("users/{blockerId}/blocked")]
    public Task<BlockPage> List(string blockerId, int? page, int? pageSize, CancellationToken ct)
    {
        return _blocks.ListAsync(blockerId, page, pageSize, ct);
    }

    /// <summary>Both directions, for the gateway that keeps blocked users apart.</summary>
    [HttpGet("users/{userId}/ids")]
    public Task<BlockedIds> GetIds(string userId, CancellationToken ct)
    {
        return _blocks.GetIdsAsync(userId, ct);
    }
}
