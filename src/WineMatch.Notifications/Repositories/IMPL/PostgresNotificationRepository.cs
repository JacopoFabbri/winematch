using Microsoft.EntityFrameworkCore;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Notifications.Repositories.IMPL;

public sealed class PostgresNotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext _db;

    public PostgresNotificationRepository(NotificationsDbContext db)
    {
        _db = db;
    }

    public async Task<Guid> UpsertAsync(Notification notification, CancellationToken ct)
    {
        await _db.UpsertAsync(notification, Refresh, ct);
        return await _db.Notifications.AsNoTracking()
            .Where(n => n.UserId == notification.UserId && n.GroupKey == notification.GroupKey)
            .Select(n => n.Id)
            .FirstAsync(ct);

        Task<int> Refresh(CancellationToken token)
        {
            return _db.Notifications
                .Where(n => n.UserId == notification.UserId && n.GroupKey == notification.GroupKey)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(n => n.CreatedAt, notification.CreatedAt)
                        .SetProperty(n => n.ReadAt, (DateTimeOffset?)null)
                        .SetProperty(n => n.ActorId, notification.ActorId)
                        .SetProperty(n => n.PostId, notification.PostId)
                        .SetProperty(n => n.EventId, notification.EventId),
                    token);
        }
    }

    public async Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var query = _db.Notifications.AsNoTracking().Where(n => n.UserId == userId);
        var total = await query.CountAsync(ct);
        var items = await query.OrderByDescending(n => n.CreatedAt).ThenBy(n => n.Id).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct)
    {
        return _db.Notifications.CountAsync(n => n.UserId == userId && n.ReadAt == null, ct);
    }

    public Task MarkReadAsync(string userId, IReadOnlyList<Guid>? ids, DateTimeOffset now, CancellationToken ct)
    {
        var query = _db.Notifications.Where(n => n.UserId == userId && n.ReadAt == null);
        if (ids is not null)
        {
            var array = ids.ToArray();
            query = query.Where(n => array.Contains(n.Id));
        }

        return query.ExecuteUpdateAsync(s => s.SetProperty(n => n.ReadAt, now), ct);
    }

    public Task DeleteAsync(string userId, string groupKey, CancellationToken ct)
    {
        return _db.Notifications.Where(n => n.UserId == userId && n.GroupKey == groupKey).ExecuteDeleteAsync(ct);
    }

    public Task DeletePostAsync(Guid postId, CancellationToken ct)
    {
        return _db.Notifications.Where(n => n.PostId == postId).ExecuteDeleteAsync(ct);
    }

    public Task DeleteEventAsync(Guid eventId, CancellationToken ct)
    {
        return _db.Notifications.Where(n => n.EventId == eventId).ExecuteDeleteAsync(ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Notifications.Where(n => n.UserId == userId || n.ActorId == userId).ExecuteDeleteAsync(ct);
    }
}
