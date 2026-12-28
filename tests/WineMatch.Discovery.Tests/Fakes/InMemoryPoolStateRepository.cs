using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;

namespace WineMatch.Discovery.Tests.Fakes;

public sealed class InMemoryPoolStateRepository : IPoolStateRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, PoolSettings> _settings = new(StringComparer.Ordinal);
    private readonly Dictionary<(string Viewer, string Seen), DateTimeOffset> _seen = [];
    private readonly Dictionary<string, SyncCursor> _cursors = new(StringComparer.Ordinal);

    public HashSet<string> SeenBy(string viewerId)
    {
        lock (_gate)
        {
            return _seen.Keys.Where(k => k.Viewer == viewerId).Select(k => k.Seen).ToHashSet(StringComparer.Ordinal);
        }
    }

    public Task<PoolSettings?> GetSettingsAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_settings.GetValueOrDefault(userId));
        }
    }

    public Task SaveSettingsAsync(PoolSettings settings, CancellationToken ct)
    {
        lock (_gate)
        {
            _settings[settings.UserId] = settings;
            return Task.CompletedTask;
        }
    }

    public Task MarkSeenAsync(string viewerId, IReadOnlyList<string> userIds, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var userId in userIds)
            {
                _seen.TryAdd((viewerId, userId), now);
            }

            return Task.CompletedTask;
        }
    }

    public Task<SyncCursor> GetCursorAsync(string name, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_cursors.GetValueOrDefault(name) ?? SyncCursor.Start(name));
        }
    }

    public Task SaveCursorAsync(SyncCursor cursor, CancellationToken ct)
    {
        lock (_gate)
        {
            _cursors[cursor.Name] = cursor;
            return Task.CompletedTask;
        }
    }

    public Task<(int Settings, int Seen)> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var settings = _settings.Remove(userId) ? 1 : 0;
            var keys = _seen.Keys.Where(k => k.Viewer == userId || k.Seen == userId).ToList();
            foreach (var key in keys)
            {
                _seen.Remove(key);
            }

            return Task.FromResult((settings, keys.Count));
        }
    }
}
