using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class BlockService : IBlockService
{
    private readonly IBlockSubService _blocks;
    private readonly IFollowEventsSubService _events;
    private readonly TimeProvider _time;

    public BlockService(IBlockSubService blocks, IFollowEventsSubService events, TimeProvider time)
    {
        _blocks = blocks;
        _events = events;
        _time = time;
    }

    public async Task BlockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        foreach (var request in await _blocks.BlockAsync(blockerId, blockedId, now, ct))
        {
            await _events.WithdrawnAsync(request.FollowerId, request.FolloweeId, now, ct);
        }
    }

    public Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        return _blocks.UnblockAsync(blockerId, blockedId, ct);
    }

    public Task<BlockPage> ListAsync(string blockerId, int? page, int? pageSize, CancellationToken ct)
    {
        return _blocks.ListAsync(blockerId, PageRequest.Create(page, pageSize), ct);
    }

    public Task<BlockedIds> GetIdsAsync(string userId, CancellationToken ct)
    {
        return _blocks.GetIdsAsync(userId, ct);
    }
}
