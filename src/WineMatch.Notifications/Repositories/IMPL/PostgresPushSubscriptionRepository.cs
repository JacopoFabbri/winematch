using Microsoft.EntityFrameworkCore;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Notifications.Repositories.IMPL;

public sealed class PostgresPushSubscriptionRepository : IPushSubscriptionRepository
{
    private readonly NotificationsDbContext _db;

    public PostgresPushSubscriptionRepository(NotificationsDbContext db)
    {
        _db = db;
    }

    public Task SaveAsync(PushSubscription subscription, CancellationToken ct)
    {
        return _db.UpsertAsync(subscription, Replace, ct);

        Task<int> Replace(CancellationToken token)
        {
            return _db.PushSubscriptions
                .Where(s => s.Endpoint == subscription.Endpoint)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(x => x.UserId, subscription.UserId)
                        .SetProperty(x => x.P256dh, subscription.P256dh)
                        .SetProperty(x => x.Auth, subscription.Auth)
                        .SetProperty(x => x.CreatedAt, subscription.CreatedAt),
                    token);
        }
    }

    public async Task<IReadOnlyList<PushSubscription>> ListAsync(string userId, CancellationToken ct)
    {
        return await _db.PushSubscriptions.AsNoTracking().Where(s => s.UserId == userId).ToListAsync(ct);
    }

    public Task<int> CountAsync(string userId, CancellationToken ct)
    {
        return _db.PushSubscriptions.CountAsync(s => s.UserId == userId, ct);
    }

    public Task DeleteAsync(string userId, string endpoint, CancellationToken ct)
    {
        return _db.PushSubscriptions.Where(s => s.UserId == userId && s.Endpoint == endpoint).ExecuteDeleteAsync(ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        return _db.PushSubscriptions.Where(s => s.Id == id).ExecuteDeleteAsync(ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.PushSubscriptions.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
