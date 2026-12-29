using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

/// <summary>Blocks in memory; names come from the in-memory profiles, as the join of the real repository does.</summary>
public sealed class InMemoryBlockRepository : IBlockRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<(string Blocker, string Blocked), Block> _blocks = [];
    private readonly InMemoryProfileRepository _profiles;

    public InMemoryBlockRepository(InMemoryProfileRepository profiles)
    {
        _profiles = profiles;
    }

    public Task<bool> TryAddAsync(Block block, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_blocks.TryAdd((block.BlockerId, block.BlockedId), block));
        }
    }

    public Task<bool> DeleteAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_blocks.Remove((blockerId, blockedId)));
        }
    }

    public Task<bool> ExistsBetweenAsync(string userId, string otherId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_blocks.ContainsKey((userId, otherId)) || _blocks.ContainsKey((otherId, userId)));
        }
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListAsync(string blockerId, PageRequest page, CancellationToken ct)
    {
        List<Block> rows;
        lock (_gate)
        {
            rows = _blocks.Values.Where(b => b.BlockerId == blockerId).OrderByDescending(b => b.CreatedAt).ThenBy(b => b.BlockedId, StringComparer.Ordinal).ToList();
        }

        var items = new List<FollowUser>();
        foreach (var row in rows.Skip(page.Skip).Take(page.PageSize))
        {
            var profile = await _profiles.GetAsync(row.BlockedId, ct);
            items.Add(new FollowUser(row.BlockedId, profile?.DisplayName ?? string.Empty, row.CreatedAt));
        }

        return (items, rows.Count);
    }

    public Task<IReadOnlyList<string>> ListBlockedIdsAsync(string blockerId, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<string> ids = [.. _blocks.Keys.Where(k => k.Blocker == blockerId).Select(k => k.Blocked)];
            return Task.FromResult(ids);
        }
    }

    public Task<IReadOnlyList<string>> ListBlockerIdsAsync(string blockedId, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<string> ids = [.. _blocks.Keys.Where(k => k.Blocked == blockedId).Select(k => k.Blocker)];
            return Task.FromResult(ids);
        }
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var keys = _blocks.Keys.Where(k => k.Blocker == userId || k.Blocked == userId).ToList();
            foreach (var key in keys)
            {
                _blocks.Remove(key);
            }

            return Task.FromResult(keys.Count);
        }
    }
}
