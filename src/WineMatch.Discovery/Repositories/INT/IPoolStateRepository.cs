using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Repositories.INT;

/// <summary>What the pool remembers of a viewer: saved filters and the cards already seen. Plus the sync cursor.</summary>
public interface IPoolStateRepository
{
    Task<PoolSettings?> GetSettingsAsync(string userId, CancellationToken ct);

    Task SaveSettingsAsync(PoolSettings settings, CancellationToken ct);

    /// <summary>Idempotent: a card seen twice keeps the first time.</summary>
    Task MarkSeenAsync(string viewerId, IReadOnlyList<string> userIds, DateTimeOffset now, CancellationToken ct);

    Task<SyncCursor> GetCursorAsync(string name, CancellationToken ct);

    Task SaveCursorAsync(SyncCursor cursor, CancellationToken ct);

    /// <summary>Settings and seen rows removed (as viewer and as seen).</summary>
    Task<(int Settings, int Seen)> DeleteUserDataAsync(string userId, CancellationToken ct);
}
