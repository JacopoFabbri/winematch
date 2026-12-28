using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresDeviceRepository : IDeviceRepository
{
    private readonly ChatDbContext _db;

    public PostgresDeviceRepository(ChatDbContext db)
    {
        _db = db;
    }

    public async Task AddAsync(Device device, CancellationToken ct)
    {
        var entry = _db.Devices.Add(device);
        await _db.SaveChangesAsync(ct);
        entry.State = EntityState.Detached;
    }

    public Task<Device?> FindAsync(Guid deviceId, CancellationToken ct)
    {
        return _db.Devices.AsNoTracking().FirstOrDefaultAsync(d => d.DeviceId == deviceId, ct);
    }

    public async Task<IReadOnlyList<Device>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        return await _db.Devices.AsNoTracking().Where(d => ids.Contains(d.UserId)).OrderBy(d => d.UserId).ThenBy(d => d.CreatedAt).ToListAsync(ct);
    }

    public Task<int> CountAsync(string userId, CancellationToken ct)
    {
        return _db.Devices.CountAsync(d => d.UserId == userId, ct);
    }

    public Task TouchAsync(Guid deviceId, DateTimeOffset now, CancellationToken ct)
    {
        return _db.Devices.Where(d => d.DeviceId == deviceId).ExecuteUpdateAsync(s => s.SetProperty(d => d.LastSeenAt, now), ct);
    }

    public async Task<bool> DeleteAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return await _db.Devices.Where(d => d.DeviceId == deviceId && d.UserId == userId).ExecuteDeleteAsync(ct) > 0;
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Devices.Where(d => d.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
