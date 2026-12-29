using System.Collections.Concurrent;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;

namespace WineMatch.Social.Tests.Fakes;

/// <summary>Accepted follows in memory: <c>Follow(a, b)</c> means a follows b.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly ConcurrentDictionary<(string Follower, string Followee), bool> _follows = new();
    private readonly ConcurrentDictionary<(string Blocker, string Blocked), bool> _blocks = new();

    public void Follow(string follower, string followee)
    {
        _follows[(follower, followee)] = true;
    }

    /// <summary>Like Profiles: a block also removes the follows between the two.</summary>
    public void Unfollow(string follower, string followee)
    {
        _follows.TryRemove((follower, followee), out _);
    }

    public void Block(string blocker, string blocked)
    {
        _blocks[(blocker, blocked)] = true;
        _follows.TryRemove((blocker, blocked), out _);
        _follows.TryRemove((blocked, blocker), out _);
    }

    public Task<BlockedRef> GetBlockedAsync(string userId, CancellationToken ct)
    {
        var blocked = _blocks.Keys.Where(k => k.Blocker == userId).Select(k => k.Blocked).ToList();
        var blockedBy = _blocks.Keys.Where(k => k.Blocked == userId).Select(k => k.Blocker).ToList();
        return Task.FromResult(new BlockedRef(blocked, blockedBy));
    }

    public void Mutual(string a, string b)
    {
        Follow(a, b);
        Follow(b, a);
    }

    public Task<RelationRef> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        return Task.FromResult(new RelationRef(viewerId == ownerId || _follows.ContainsKey((viewerId, ownerId))));
    }

    public Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(new UserIdList(_follows.Keys.Where(k => k.Follower == userId).Select(k => k.Followee).ToList()));
    }

    public Task<IReadOnlyList<UserRef>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        IReadOnlyList<UserRef> mutuals = _follows.Keys
            .Where(k => k.Follower == userId && _follows.ContainsKey((k.Followee, userId)))
            .Select(k => new UserRef(k.Followee))
            .ToList();
        return Task.FromResult(mutuals);
    }
}
