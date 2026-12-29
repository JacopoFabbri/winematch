using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class BlockSubService : IBlockSubService
{
    private readonly IBlockRepository _blocks;
    private readonly IFollowRepository _follows;

    public BlockSubService(IBlockRepository blocks, IFollowRepository follows)
    {
        _blocks = blocks;
        _follows = follows;
    }

    public async Task<IReadOnlyList<Follow>> BlockAsync(string blockerId, string blockedId, DateTimeOffset now, CancellationToken ct)
    {
        if (string.Equals(blockerId, blockedId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.BlockSelf, "A user cannot block themselves.");
        }

        await _blocks.TryAddAsync(Block.Create(blockerId, blockedId, now), ct);
        var removed = new List<Follow>();
        foreach (var (followerId, followeeId) in new[] { (blockerId, blockedId), (blockedId, blockerId) })
        {
            var follow = await _follows.FindAsync(followerId, followeeId, ct);
            if (follow is not null && await _follows.DeleteAsync(followerId, followeeId, follow.Status, ct) && follow.Status == FollowStatus.Pending)
            {
                removed.Add(follow);
            }
        }

        return removed;
    }

    public Task UnblockAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        return _blocks.DeleteAsync(blockerId, blockedId, ct);
    }

    public async Task EnsureNotBlockedAsync(string userId, string otherId, CancellationToken ct)
    {
        if (await _blocks.ExistsBetweenAsync(userId, otherId, ct))
        {
            throw new WineMatchException(ErrorCodes.ProfileNotFound, $"{userId} and {otherId} are blocked.", StatusCodes.Status404NotFound);
        }
    }

    public async Task<BlockPage> ListAsync(string blockerId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _blocks.ListAsync(blockerId, page, ct);
        return new BlockPage(items, page.Page, page.PageSize, total);
    }

    public async Task<BlockedIds> GetIdsAsync(string userId, CancellationToken ct)
    {
        return new BlockedIds(await _blocks.ListBlockedIdsAsync(userId, ct), await _blocks.ListBlockerIdsAsync(userId, ct));
    }
}
