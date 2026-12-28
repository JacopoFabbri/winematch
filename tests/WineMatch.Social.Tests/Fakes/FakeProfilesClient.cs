using System.Collections.Concurrent;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;

namespace WineMatch.Social.Tests.Fakes;

/// <summary>Accepted follows in memory: <c>Follow(a, b)</c> means a follows b.</summary>
public sealed class FakeProfilesClient : IProfilesClient
{
    private readonly ConcurrentDictionary<(string Follower, string Followee), bool> _follows = new();

    public void Follow(string follower, string followee)
    {
        _follows[(follower, followee)] = true;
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
