using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Controllers;

/// <summary>
/// Blocking: the two users stop seeing each other's profile, meeting in the pool, writing in chat and inviting each
/// other; the follows between them are removed. Unblocking does not restore the follows.
/// </summary>
[ApiController]
[Route("api/v1/blocks")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class BlocksController : V1ControllerBase
{
    private readonly IBlockCheckSubService _blocks;
    private readonly ISocialV1Mapper _mapper;

    public BlocksController(IBlockCheckSubService blocks, ISocialV1Mapper mapper)
    {
        _blocks = blocks;
        _mapper = mapper;
    }

    /// <summary>The users the caller blocked, newest first (<c>since</c> is when).</summary>
    [HttpGet]
    public async Task<FollowPageResult> List([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _mapper.ToFollowPage(await _blocks.ListAsync(CurrentUserId, page, pageSize, ct));
    }

    [HttpPut("{userId}")]
    public async Task<IActionResult> Block(string userId, CancellationToken ct)
    {
        await _blocks.BlockAsync(CurrentUserId, userId, ct);
        return NoContent();
    }

    [HttpDelete("{userId}")]
    public async Task<IActionResult> Unblock(string userId, CancellationToken ct)
    {
        await _blocks.UnblockAsync(CurrentUserId, userId, ct);
        return NoContent();
    }
}
