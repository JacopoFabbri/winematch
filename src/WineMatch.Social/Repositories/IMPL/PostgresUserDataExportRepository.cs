using Microsoft.EntityFrameworkCore;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly SocialDbContext _db;

    public PostgresUserDataExportRepository(SocialDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var posts = await _db.Posts.AsNoTracking().Where(p => p.AuthorId == userId).OrderBy(p => p.CreatedAt).ToListAsync(ct);
        var comments = await _db.Comments.AsNoTracking().Where(c => c.AuthorId == userId).OrderBy(c => c.CreatedAt).ToListAsync(ct);
        var likes = await _db.Likes.AsNoTracking().Where(l => l.UserId == userId).OrderBy(l => l.CreatedAt).ToListAsync(ct);
        var tags = await _db.Tags.AsNoTracking().Where(t => t.UserId == userId).OrderBy(t => t.PostId).ToListAsync(ct);
        return new UserDataExport(posts, comments, likes, tags);
    }
}
