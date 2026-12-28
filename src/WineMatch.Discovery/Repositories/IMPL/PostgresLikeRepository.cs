using Microsoft.EntityFrameworkCore;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Discovery.Repositories.IMPL;

public sealed class PostgresLikeRepository : ILikeRepository
{
    private readonly DiscoveryDbContext _db;

    public PostgresLikeRepository(DiscoveryDbContext db)
    {
        _db = db;
    }

    public Task<bool> AddAsync(TasteLike tasteLike, CancellationToken ct)
    {
        return _db.TryInsertAsync(tasteLike, ct);
    }

    public async Task<bool> RemoveAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        return await _db.Likes.Where(l => l.FromUserId == fromUserId && l.ToUserId == toUserId).ExecuteDeleteAsync(ct) > 0;
    }

    public Task<bool> ExistsAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        return _db.Likes.AsNoTracking().AnyAsync(l => l.FromUserId == fromUserId && l.ToUserId == toUserId, ct);
    }

    public async Task<ReceivedLikePage> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var received = _db.Likes.AsNoTracking().Where(l => l.ToUserId == userId);
        var total = await received.CountAsync(ct);
        var likes = await received
            .OrderByDescending(l => l.CreatedAt)
            .ThenBy(l => l.FromUserId)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);
        return new ReceivedLikePage(likes.ConvertAll(ToReceived), page.Page, page.PageSize, total);
    }

    public Task<int> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _db.Likes.Where(l => l.FromUserId == userId || l.ToUserId == userId).ExecuteDeleteAsync(ct);
    }

    private static ReceivedLike ToReceived(TasteLike like)
    {
        return like.ToReceived();
    }
}
