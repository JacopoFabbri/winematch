using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Controllers;

/// <summary>The pool of the caller: cards to scroll, cards seen, filters saved as defaults.</summary>
[ApiController]
[Route("api/v1/pool")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class PoolController : V1ControllerBase
{
    private readonly IPoolViewService _pool;
    private readonly IDiscoveryClient _discovery;
    private readonly IV1Mapper _mapper;

    public PoolController(IPoolViewService pool, IDiscoveryClient discovery, IV1Mapper mapper)
    {
        _pool = pool;
        _discovery = discovery;
        _mapper = mapper;
    }

    /// <summary>The next cards never seen; repeating the call before marking them gives the same cards.</summary>
    [HttpGet]
    public Task<PoolPageResult> Get([FromQuery] int? limit, CancellationToken ct)
    {
        return _pool.GetPoolAsync(CurrentUserId, limit, ct);
    }

    [HttpPost("seen")]
    public async Task<IActionResult> MarkSeen(MarkSeenV1Request request, CancellationToken ct)
    {
        await _discovery.MarkSeenAsync(CurrentUserId, new MarkSeenDto(request.UserIds), ct);
        return NoContent();
    }

    [HttpGet("settings")]
    public async Task<PoolSettingsResult> GetSettings(CancellationToken ct)
    {
        return _mapper.ToPoolSettings(await _discovery.GetSettingsAsync(CurrentUserId, ct));
    }

    [HttpPut("settings")]
    public async Task<PoolSettingsResult> SaveSettings(SavePoolSettingsV1Request request, CancellationToken ct)
    {
        return _mapper.ToPoolSettings(await _discovery.SaveSettingsAsync(CurrentUserId, _mapper.ToSavePoolSettings(request), ct));
    }
}
