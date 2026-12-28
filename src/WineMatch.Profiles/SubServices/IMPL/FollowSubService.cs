using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class FollowSubService : IFollowSubService
{
    /// <summary>The feed and the tag check read at most this many followed users.</summary>
    internal const int MaxFollowingIds = 5000;

    internal const int MaxMutuals = 500;

    private readonly IFollowRepository _follows;

    public FollowSubService(IFollowRepository follows)
    {
        _follows = follows;
    }

    public async Task<bool> RequestAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct)
    {
        if (string.Equals(followerId, followeeId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.FollowSelf, "A user cannot follow themselves.");
        }

        return await _follows.TryAddAsync(Follow.Request(followerId, followeeId, now), ct);
    }

    public async Task<bool> UnfollowAsync(string followerId, string followeeId, CancellationToken ct)
    {
        if (await _follows.DeleteAsync(followerId, followeeId, FollowStatus.Pending, ct))
        {
            return true;
        }

        await _follows.DeleteAsync(followerId, followeeId, FollowStatus.Accepted, ct);
        return false;
    }

    public async Task AcceptAsync(string userId, string followerId, DateTimeOffset now, CancellationToken ct)
    {
        if (!await _follows.AcceptAsync(followerId, userId, now, ct))
        {
            throw new WineMatchException(ErrorCodes.FollowRequestNotFound, $"No pending request from {followerId}.", StatusCodes.Status404NotFound);
        }
    }

    public Task<bool> DeclineAsync(string userId, string followerId, CancellationToken ct)
    {
        return _follows.DeleteAsync(followerId, userId, FollowStatus.Pending, ct);
    }

    public Task RemoveFollowerAsync(string userId, string followerId, CancellationToken ct)
    {
        return _follows.DeleteAsync(followerId, userId, FollowStatus.Accepted, ct);
    }

    public async Task<RelationView> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        var outgoing = await _follows.FindAsync(viewerId, ownerId, ct);
        var incoming = await _follows.FindAsync(ownerId, viewerId, ct);
        return RelationView.Create(viewerId, ownerId, outgoing, incoming);
    }

    public Task<FollowCounts> CountAsync(string userId, CancellationToken ct)
    {
        return _follows.CountAsync(userId, ct);
    }

    public async Task<FollowPage> ListRequestsAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _follows.ListFollowersAsync(userId, FollowStatus.Pending, page, ct);
        return new FollowPage(items, page.Page, page.PageSize, total);
    }

    public async Task<FollowPage> ListFollowersAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _follows.ListFollowersAsync(userId, FollowStatus.Accepted, page, ct);
        return new FollowPage(items, page.Page, page.PageSize, total);
    }

    public async Task<FollowPage> ListFollowingAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _follows.ListFollowingAsync(userId, page, ct);
        return new FollowPage(items, page.Page, page.PageSize, total);
    }

    public async Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct)
    {
        return new UserIdList(await _follows.ListFollowingIdsAsync(userId, MaxFollowingIds, ct));
    }

    public Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        return _follows.ListMutualsAsync(userId, MaxMutuals, ct);
    }
}
