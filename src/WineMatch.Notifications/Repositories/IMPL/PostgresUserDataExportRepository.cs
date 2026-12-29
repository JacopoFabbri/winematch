using Microsoft.EntityFrameworkCore;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;

namespace WineMatch.Notifications.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly NotificationsDbContext _db;

    public PostgresUserDataExportRepository(NotificationsDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var notifications = await _db.Notifications.AsNoTracking().Where(n => n.UserId == userId).OrderBy(n => n.CreatedAt).ToListAsync(ct);
        var preferences = await _db.Preferences.AsNoTracking().Where(p => p.UserId == userId).OrderBy(p => p.Type).ToListAsync(ct);
        var settings = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        // EF projection: the push keys are secrets of the browser, not data about the user.
        var push = await _db.PushSubscriptions.AsNoTracking()
            .Where(p => p.UserId == userId)
            .OrderBy(p => p.CreatedAt)
            .Select(p => new ExportedPushSubscription(p.Id, p.Endpoint, p.CreatedAt))
            .ToListAsync(ct);
        return new UserDataExport(notifications, preferences, settings, push);
    }
}
