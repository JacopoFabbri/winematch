using Microsoft.EntityFrameworkCore;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Notifications.Repositories.IMPL;

public sealed class PostgresVapidKeyRepository : IVapidKeyRepository
{
    private readonly NotificationsDbContext _db;

    public PostgresVapidKeyRepository(NotificationsDbContext db)
    {
        _db = db;
    }

    public Task<VapidKey?> GetAsync(CancellationToken ct)
    {
        return _db.VapidKeys.AsNoTracking().FirstOrDefaultAsync(v => v.Id == VapidKey.SingletonId, ct);
    }

    public async Task<VapidKey> AddIfMissingAsync(VapidKey key, CancellationToken ct)
    {
        await _db.TryInsertAsync(key, ct);
        return await _db.VapidKeys.AsNoTracking().FirstAsync(v => v.Id == VapidKey.SingletonId, ct);
    }
}
