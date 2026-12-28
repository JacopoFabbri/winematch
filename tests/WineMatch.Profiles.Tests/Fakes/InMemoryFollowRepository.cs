using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

/// <summary>Follows in memory; names come from the in-memory profiles, as the join of the real repository does.</summary>
public sealed class InMemoryFollowRepository : IFollowRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<(string Follower, string Followee), Follow> _follows = [];
    private readonly InMemoryProfileRepository _profiles;

    public InMemoryFollowRepository(InMemoryProfileRepository profiles)
    {
        _profiles = profiles;
    }

    public Task<Follow?> FindAsync(string followerId, string followeeId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_follows.GetValueOrDefault((followerId, followeeId)));
        }
    }

    public Task<bool> TryAddAsync(Follow follow, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_follows.TryAdd((follow.FollowerId, follow.FolloweeId), follow));
        }
    }

    public Task<bool> AcceptAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_follows.TryGetValue((followerId, followeeId), out var follow) || follow.Status != FollowStatus.Pending)
            {
                return Task.FromResult(false);
            }

            _follows[(followerId, followeeId)] = follow with { Status = FollowStatus.Accepted, AcceptedAt = now };
            return Task.FromResult(true);
        }
    }

    public Task<bool> DeleteAsync(string followerId, string followeeId, FollowStatus status, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_follows.TryGetValue((followerId, followeeId), out var follow) || follow.Status != status)
            {
                return Task.FromResult(false);
            }

            return Task.FromResult(_follows.Remove((followerId, followeeId)));
        }
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowersAsync(string userId, FollowStatus status, PageRequest page, CancellationToken ct)
    {
        var rows = Snapshot().Where(f => f.FolloweeId == userId && f.Status == status).OrderByDescending(f => f.AcceptedAt ?? f.CreatedAt).ToList();
        return (await NamedAsync(rows.Skip(page.Skip).Take(page.PageSize), true, ct), rows.Count);
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowingAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var rows = Snapshot().Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted).OrderByDescending(f => f.AcceptedAt).ToList();
        return (await NamedAsync(rows.Skip(page.Skip).Take(page.PageSize), false, ct), rows.Count);
    }

    public Task<FollowCounts> CountAsync(string userId, CancellationToken ct)
    {
        var rows = Snapshot();
        return Task.FromResult(new FollowCounts(
            rows.Count(f => f.FolloweeId == userId && f.Status == FollowStatus.Accepted),
            rows.Count(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted),
            rows.Count(f => f.FolloweeId == userId && f.Status == FollowStatus.Pending)));
    }

    public Task<IReadOnlyList<string>> ListFollowingIdsAsync(string userId, int limit, CancellationToken ct)
    {
        IReadOnlyList<string> ids = Snapshot().Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted).Select(f => f.FolloweeId).Order().Take(limit).ToList();
        return Task.FromResult(ids);
    }

    public async Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, int limit, CancellationToken ct)
    {
        var rows = Snapshot();
        var mutual = rows.Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted
            && rows.Any(b => b.FollowerId == f.FolloweeId && b.FolloweeId == userId && b.Status == FollowStatus.Accepted));
        var named = await NamedAsync(mutual, false, ct);
        return named.OrderBy(u => u.DisplayName, StringComparer.Ordinal).Take(limit).ToList();
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var keys = _follows.Keys.Where(k => k.Follower == userId || k.Followee == userId).ToList();
            keys.ForEach(k => _follows.Remove(k));
            return Task.FromResult(keys.Count);
        }
    }

    private List<Follow> Snapshot()
    {
        lock (_gate)
        {
            return _follows.Values.ToList();
        }
    }

    private async Task<IReadOnlyList<FollowUser>> NamedAsync(IEnumerable<Follow> rows, bool followerSide, CancellationToken ct)
    {
        var users = new List<FollowUser>();
        foreach (var follow in rows)
        {
            var other = followerSide ? follow.FollowerId : follow.FolloweeId;
            var profile = await _profiles.GetAsync(other, ct);
            if (profile is not null)
            {
                users.Add(new FollowUser(other, profile.DisplayName, follow.AcceptedAt ?? follow.CreatedAt));
            }
        }

        return users;
    }
}
