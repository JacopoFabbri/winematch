using WineMatch.Profiles.Models;
using WineMatch.Profiles.Services.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.Services.IMPL;

public sealed class FollowService : IFollowService
{
    private readonly IFollowSubService _follows;
    private readonly IFollowEventsSubService _events;
    private readonly IProfileStoreSubService _profiles;
    private readonly IBlockSubService _blocks;
    private readonly TimeProvider _time;

    public FollowService(IFollowSubService follows, IFollowEventsSubService events, IProfileStoreSubService profiles, IBlockSubService blocks, TimeProvider time)
    {
        _follows = follows;
        _events = events;
        _profiles = profiles;
        _blocks = blocks;
        _time = time;
    }

    public async Task<RelationView> RequestAsync(string followerId, string followeeId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        // Both need a profile: the request lists show the follower's name, and an account without profile (an admin)
        // is not part of the social network.
        await _profiles.GetAsync(followeeId, ct);
        await _profiles.GetAsync(followerId, ct);
        await _blocks.EnsureNotBlockedAsync(followerId, followeeId, ct);
        if (await _follows.RequestAsync(followerId, followeeId, now, ct))
        {
            await _events.RequestedAsync(followerId, followeeId, now, ct);
        }

        return await _follows.GetRelationAsync(followerId, followeeId, ct);
    }

    public async Task UnfollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        if (await _follows.UnfollowAsync(followerId, followeeId, ct))
        {
            await _events.WithdrawnAsync(followerId, followeeId, _time.GetUtcNow(), ct);
        }
    }

    public Task AcceptAsync(string userId, string followerId, CancellationToken ct)
    {
        return _follows.AcceptAsync(userId, followerId, _time.GetUtcNow(), ct);
    }

    public async Task DeclineAsync(string userId, string followerId, CancellationToken ct)
    {
        if (await _follows.DeclineAsync(userId, followerId, ct))
        {
            await _events.WithdrawnAsync(followerId, userId, _time.GetUtcNow(), ct);
        }
    }

    public Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct)
    {
        return _follows.RemoveFollowerAsync(userId, followerId, ct);
    }

    public Task<RelationView> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        return _follows.GetRelationAsync(viewerId, ownerId, ct);
    }

    public Task<FollowCounts> CountAsync(string userId, CancellationToken ct)
    {
        return _follows.CountAsync(userId, ct);
    }

    public Task<FollowPage> ListRequestsAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListRequestsAsync(userId, PageRequest.Create(page, pageSize), ct);
    }

    public Task<FollowPage> ListFollowersAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListFollowersAsync(userId, PageRequest.Create(page, pageSize), ct);
    }

    public Task<FollowPage> ListFollowingAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _follows.ListFollowingAsync(userId, PageRequest.Create(page, pageSize), ct);
    }

    public Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct)
    {
        return _follows.ListFollowingIdsAsync(userId, ct);
    }

    public Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        return _follows.ListMutualsAsync(userId, ct);
    }
}
