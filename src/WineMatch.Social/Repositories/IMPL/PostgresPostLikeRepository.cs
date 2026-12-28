using Microsoft.EntityFrameworkCore;
using WineMatch.ServiceDefaults.Persistence;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Repositories.IMPL;

public sealed class PostgresPostLikeRepository : IPostLikeRepository
{
    private readonly SocialDbContext _db;

    public PostgresPostLikeRepository(SocialDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(PostLike postLike, CancellationToken ct)
    {
        return _db.TryInsertAsync(postLike, ct);
    }

    public async Task<bool> DeleteAsync(Guid postId, string userId, CancellationToken ct)
    {
        return await _db.Likes.Where(l => l.PostId == postId && l.UserId == userId).ExecuteDeleteAsync(ct) == 1;
    }

    public Task<int> CountAsync(Guid postId, CancellationToken ct)
    {
        return _db.Likes.CountAsync(l => l.PostId == postId, ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Likes.Where(l => l.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
