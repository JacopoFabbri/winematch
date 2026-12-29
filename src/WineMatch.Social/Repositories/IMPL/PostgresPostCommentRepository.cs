using Microsoft.EntityFrameworkCore;
using WineMatch.ServiceDefaults.Persistence;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Repositories.IMPL;

public sealed class PostgresPostCommentRepository : IPostCommentRepository
{
    private readonly SocialDbContext _db;

    public PostgresPostCommentRepository(SocialDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(PostComment comment, CancellationToken ct)
    {
        return _db.TryInsertAsync(comment, ct);
    }

    public Task<PostComment?> GetAsync(Guid commentId, CancellationToken ct)
    {
        return _db.Comments.AsNoTracking().FirstOrDefaultAsync(c => c.Id == commentId, ct);
    }

    public async Task<(IReadOnlyList<PostComment> Items, int Total)> ListAsync(Guid postId, IReadOnlyList<string> hiddenUserIds, PageRequest page, CancellationToken ct)
    {
        var query = _db.Comments.AsNoTracking().Where(c => c.PostId == postId && !hiddenUserIds.Contains(c.AuthorId));
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(c => c.CreatedAt).ThenBy(c => c.Id).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<bool> DeleteAsync(Guid commentId, CancellationToken ct)
    {
        return await _db.Comments.Where(c => c.Id == commentId).ExecuteDeleteAsync(ct) == 1;
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Comments.Where(c => c.AuthorId == userId).ExecuteDeleteAsync(ct);
    }
}
