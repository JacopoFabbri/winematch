using Microsoft.Extensions.Caching.Memory;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Blocks;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class BlockCheckSubService : IBlockCheckSubService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    private readonly IProfilesClient _profiles;
    private readonly IMemoryCache _cache;

    public BlockCheckSubService(IProfilesClient profiles, IMemoryCache cache)
    {
        _profiles = profiles;
        _cache = cache;
    }

    public async Task<BlockSet> GetAsync(string userId, CancellationToken ct)
    {
        var key = new BlockCacheKey(userId);
        if (_cache.TryGetValue(key, out BlockSet? cached) && cached is not null)
        {
            return cached;
        }

        var set = BlockSet.From(await _profiles.GetBlockedIdsAsync(userId, ct));
        _cache.Set(key, set, CacheDuration);
        return set;
    }

    public async Task EnsureNotBlockedAsync(string userId, string otherId, CancellationToken ct)
    {
        if ((await GetAsync(userId, ct)).Contains(otherId))
        {
            throw new WineMatchException(ErrorCodes.ProfileNotFound, $"{userId} and {otherId} are blocked.", StatusCodes.Status404NotFound);
        }
    }

    public async Task BlockAsync(string userId, string blockedId, CancellationToken ct)
    {
        await _profiles.BlockAsync(userId, blockedId, ct);
        Forget(userId, blockedId);
    }

    public async Task UnblockAsync(string userId, string blockedId, CancellationToken ct)
    {
        await _profiles.UnblockAsync(userId, blockedId, ct);
        Forget(userId, blockedId);
    }

    public Task<FollowPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _profiles.ListBlockedAsync(userId, page, pageSize, ct);
    }

    /// <summary>Both sets in this instance; with more gateway instances the other ones wait for the cache to expire.</summary>
    private void Forget(string userId, string otherId)
    {
        _cache.Remove(new BlockCacheKey(userId));
        _cache.Remove(new BlockCacheKey(otherId));
    }
}
