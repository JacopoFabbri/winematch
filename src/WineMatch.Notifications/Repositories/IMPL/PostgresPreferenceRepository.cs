using Microsoft.EntityFrameworkCore;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;

namespace WineMatch.Notifications.Repositories.IMPL;

public sealed class PostgresPreferenceRepository : IPreferenceRepository
{
    private readonly NotificationsDbContext _db;

    public PostgresPreferenceRepository(NotificationsDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<NotificationPreference>> ListAsync(string userId, CancellationToken ct)
    {
        return await _db.Preferences.AsNoTracking().Where(p => p.UserId == userId).ToListAsync(ct);
    }

    public Task<NotificationSettings?> GetSettingsAsync(string userId, CancellationToken ct)
    {
        return _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
    }

    public Task SaveAsync(NotificationSettings settings, IReadOnlyList<NotificationPreference> preferences, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => SaveInTransactionAsync(settings, preferences, c), ct);
    }

    /// <summary>
    /// The transaction runs inside the execution strategy: the Npgsql retry strategy refuses user transactions
    /// outside it, and retries the whole unit after a transient failure.
    /// </summary>
    private async Task SaveInTransactionAsync(NotificationSettings settings, IReadOnlyList<NotificationPreference> preferences, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        await _db.Settings.Where(s => s.UserId == settings.UserId).ExecuteDeleteAsync(ct);
        await _db.Preferences.Where(p => p.UserId == settings.UserId).ExecuteDeleteAsync(ct);
        _db.Settings.Add(settings);
        _db.Preferences.AddRange(preferences);
        await _db.SaveChangesAsync(ct);
        _db.ChangeTracker.Clear();
        await transaction.CommitAsync(ct);
    }

    public async Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        var preferences = await _db.Preferences.Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);
        var settings = await _db.Settings.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
        return preferences + settings;
    }
}
