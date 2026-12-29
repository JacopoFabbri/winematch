using System.Collections.Concurrent;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

public sealed class InMemoryProfileRepository : IProfileRepository
{
    private readonly ConcurrentDictionary<string, Profile> _profiles = new(StringComparer.Ordinal);

    public Task<Profile?> GetAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_profiles.GetValueOrDefault(userId));
    }

    public Task<Profile> SaveAsync(Profile profile, CancellationToken ct)
    {
        var saved = _profiles.AddOrUpdate(profile.UserId, profile, (_, old) => profile with { CreatedAt = old.CreatedAt });
        return Task.FromResult(saved);
    }

    public Task<bool> AddIfMissingAsync(Profile profile, CancellationToken ct)
    {
        return Task.FromResult(_profiles.TryAdd(profile.UserId, profile));
    }

    public Task<List<Profile>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        List<Profile> found = [];
        foreach (var id in userIds)
        {
            if (_profiles.TryGetValue(id, out var profile))
            {
                found.Add(profile);
            }
        }

        return Task.FromResult(found);
    }

    /// <summary>The suspended accounts are left out only by the real query (its own test).</summary>
    public Task<List<Profile>> SearchByNameAsync(string text, IReadOnlyList<string> excludedUserIds, int limit, CancellationToken ct)
    {
        var found = _profiles.Values
            .Where(p => p.DisplayName.Contains(text, StringComparison.OrdinalIgnoreCase) && !excludedUserIds.Contains(p.UserId))
            .OrderByDescending(p => p.DisplayName.StartsWith(text, StringComparison.OrdinalIgnoreCase))
            .ThenBy(p => p.DisplayName, StringComparer.Ordinal)
            .Take(limit)
            .ToList();
        return Task.FromResult(found);
    }

    public Task<List<Profile>> ListChangedAfterAsync(DateTimeOffset changedAt, string userId, int limit, CancellationToken ct)
    {
        var page = _profiles.Values
            .Where(p => p.ChangedAt > changedAt || (p.ChangedAt == changedAt && string.CompareOrdinal(p.UserId, userId) > 0))
            .OrderBy(p => p.ChangedAt)
            .ThenBy(p => p.UserId, StringComparer.Ordinal)
            .Take(limit)
            .ToList();
        return Task.FromResult(page);
    }

    public Task<bool> TouchAsync(string userId, DateTimeOffset now, CancellationToken ct)
    {
        if (!_profiles.TryGetValue(userId, out var profile))
        {
            return Task.FromResult(false);
        }

        _profiles[userId] = profile with { ChangedAt = now };
        return Task.FromResult(true);
    }

    public Task<int> DeleteAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_profiles.TryRemove(userId, out _) ? 1 : 0);
    }
}
