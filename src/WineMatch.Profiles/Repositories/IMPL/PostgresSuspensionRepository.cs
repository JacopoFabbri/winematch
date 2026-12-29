using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresSuspensionRepository : ISuspensionRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresSuspensionRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(Suspension suspension, CancellationToken ct)
    {
        return _db.TryInsertAsync(suspension, ct);
    }

    public async Task<IReadOnlyList<string>> ListSuspendedAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        return await _db.Suspensions.AsNoTracking().Where(s => userIds.Contains(s.UserId)).Select(s => s.UserId).ToListAsync(ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Suspensions.Where(s => s.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
