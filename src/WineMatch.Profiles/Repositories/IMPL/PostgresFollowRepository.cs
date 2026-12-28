using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresFollowRepository : IFollowRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresFollowRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<Follow?> FindAsync(string followerId, string followeeId, CancellationToken ct)
    {
        return _db.Follows.AsNoTracking().FirstOrDefaultAsync(f => f.FollowerId == followerId && f.FolloweeId == followeeId, ct);
    }

    public Task<bool> TryAddAsync(Follow follow, CancellationToken ct)
    {
        return _db.TryInsertAsync(follow, ct);
    }

    public async Task<bool> AcceptAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await _db.Follows
            .Where(f => f.FollowerId == followerId && f.FolloweeId == followeeId && f.Status == FollowStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.Status, FollowStatus.Accepted).SetProperty(f => f.AcceptedAt, now), ct);
        return updated == 1;
    }

    public async Task<bool> DeleteAsync(string followerId, string followeeId, FollowStatus status, CancellationToken ct)
    {
        var deleted = await _db.Follows
            .Where(f => f.FollowerId == followerId && f.FolloweeId == followeeId && f.Status == status)
            .ExecuteDeleteAsync(ct);
        return deleted == 1;
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowersAsync(string userId, FollowStatus status, PageRequest page, CancellationToken ct)
    {
        var query = from f in _db.Follows
                    where f.FolloweeId == userId && f.Status == status
                    join p in _db.Profiles on f.FollowerId equals p.UserId
                    orderby f.AcceptedAt ?? f.CreatedAt descending, f.FollowerId
                    select new FollowUser(p.UserId, p.DisplayName, f.AcceptedAt ?? f.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<(IReadOnlyList<FollowUser> Items, int Total)> ListFollowingAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var query = from f in _db.Follows
                    where f.FollowerId == userId && f.Status == FollowStatus.Accepted
                    join p in _db.Profiles on f.FolloweeId equals p.UserId
                    orderby f.AcceptedAt descending, f.FolloweeId
                    select new FollowUser(p.UserId, p.DisplayName, f.AcceptedAt ?? f.CreatedAt);
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<FollowCounts> CountAsync(string userId, CancellationToken ct)
    {
        var followers = await _db.Follows.CountAsync(f => f.FolloweeId == userId && f.Status == FollowStatus.Accepted, ct);
        var following = await _db.Follows.CountAsync(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted, ct);
        var requests = await _db.Follows.CountAsync(f => f.FolloweeId == userId && f.Status == FollowStatus.Pending, ct);
        return new FollowCounts(followers, following, requests);
    }

    public async Task<IReadOnlyList<string>> ListFollowingIdsAsync(string userId, int limit, CancellationToken ct)
    {
        return await _db.Follows
            .Where(f => f.FollowerId == userId && f.Status == FollowStatus.Accepted)
            .OrderBy(f => f.FolloweeId)
            .Select(f => f.FolloweeId)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<FollowUser>> ListMutualsAsync(string userId, int limit, CancellationToken ct)
    {
        var query = from f in _db.Follows
                    where f.FollowerId == userId && f.Status == FollowStatus.Accepted
                    where _db.Follows.Any(b => b.FollowerId == f.FolloweeId && b.FolloweeId == userId && b.Status == FollowStatus.Accepted)
                    join p in _db.Profiles on f.FolloweeId equals p.UserId
                    orderby p.DisplayName, p.UserId
                    select new FollowUser(p.UserId, p.DisplayName, f.AcceptedAt ?? f.CreatedAt);
        return await query.Take(limit).ToListAsync(ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Follows.Where(f => f.FollowerId == userId || f.FolloweeId == userId).ExecuteDeleteAsync(ct);
    }
}
