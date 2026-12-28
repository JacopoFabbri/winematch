using Microsoft.EntityFrameworkCore;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Discovery.Repositories.IMPL;

public sealed class PostgresPoolStateRepository : IPoolStateRepository
{
    private readonly DiscoveryDbContext _db;

    public PostgresPoolStateRepository(DiscoveryDbContext db)
    {
        _db = db;
    }

    public Task<PoolSettings?> GetSettingsAsync(string userId, CancellationToken ct)
    {
        return _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
    }

    public Task SaveSettingsAsync(PoolSettings settings, CancellationToken ct)
    {
        return _db.UpsertAsync(settings, c => UpdateSettingsAsync(settings, c), ct);
    }

    public async Task MarkSeenAsync(string viewerId, IReadOnlyList<string> userIds, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var userId in userIds.Distinct(StringComparer.Ordinal))
        {
            await _db.TryInsertAsync(SeenProfile.Create(viewerId, userId, now), ct);
        }
    }

    public async Task<SyncCursor> GetCursorAsync(string name, CancellationToken ct)
    {
        return await _db.Cursors.AsNoTracking().FirstOrDefaultAsync(c => c.Name == name, ct) ?? SyncCursor.Start(name);
    }

    public Task SaveCursorAsync(SyncCursor cursor, CancellationToken ct)
    {
        return _db.UpsertAsync(cursor, c => UpdateCursorAsync(cursor, c), ct);
    }

    public async Task<(int Settings, int Seen)> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var settings = await _db.Settings.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        var seen = await _db.Seen.Where(s => s.ViewerId == userId || s.SeenUserId == userId).ExecuteDeleteAsync(ct);
        return (settings, seen);
    }

    private Task<int> UpdateSettingsAsync(PoolSettings settings, CancellationToken ct)
    {
        return _db.Settings
            .Where(s => s.UserId == settings.UserId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(x => x.CountryCode, settings.CountryCode)
                    .SetProperty(x => x.CityOsmId, settings.CityOsmId)
                    .SetProperty(x => x.CityName, settings.CityName)
                    .SetProperty(x => x.MinAgeFilter, settings.MinAgeFilter)
                    .SetProperty(x => x.MaxAgeFilter, settings.MaxAgeFilter)
                    .SetProperty(x => x.Genders, settings.Genders)
                    .SetProperty(x => x.SimilarPercent, settings.SimilarPercent)
                    .SetProperty(x => x.UpdatedAt, settings.UpdatedAt),
                ct);
    }

    private Task<int> UpdateCursorAsync(SyncCursor cursor, CancellationToken ct)
    {
        return _db.Cursors
            .Where(c => c.Name == cursor.Name)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.ChangedAt, cursor.ChangedAt).SetProperty(c => c.UserId, cursor.UserId), ct);
    }
}
