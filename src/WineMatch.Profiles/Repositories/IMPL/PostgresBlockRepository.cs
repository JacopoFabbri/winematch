using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresBlockRepository : IBlockRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresBlockRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(Block block, CancellationToken ct)
    {
        return _db.TryInsertAsync(block, ct);
    }

    public async Task<bool> DeleteAsync(string blockerId, string blockedId, CancellationToken ct)
    {
        var deleted = await _db.Blocks.Where(b => b.BlockerId == blockerId && b.BlockedId == blockedId).ExecuteDeleteAsync(ct);
        return deleted == 1;
    }

    public Task<bool> ExistsBetweenAsync(string userId, string otherId, CancellationToken ct)
    {
        return _db.Blocks.AnyAsync(b => (b.BlockerId == userId && b.BlockedId == otherId) || (b.BlockerId == otherId && b.BlockedId == userId), ct);
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListAsync(string blockerId, PageRequest page, CancellationToken ct)
    {
        var query = from b in _db.Blocks
                    where b.BlockerId == blockerId
                    join p in _db.Profiles on b.BlockedId equals p.UserId into profiles
                    from p in profiles.DefaultIfEmpty()
                    orderby b.CreatedAt descending, b.BlockedId
                    select new FollowUser(b.BlockedId, p == null ? string.Empty : p.DisplayName, b.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyList<string>> ListBlockedIdsAsync(string blockerId, CancellationToken ct)
    {
        return await _db.Blocks.AsNoTracking().Where(b => b.BlockerId == blockerId).Select(b => b.BlockedId).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<string>> ListBlockerIdsAsync(string blockedId, CancellationToken ct)
    {
        return await _db.Blocks.AsNoTracking().Where(b => b.BlockedId == blockedId).Select(b => b.BlockerId).ToListAsync(ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Blocks.Where(b => b.BlockerId == userId || b.BlockedId == userId).ExecuteDeleteAsync(ct);
    }
}
