using Microsoft.EntityFrameworkCore;
using WineMatch.ServiceDefaults.Persistence;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Repositories.IMPL;

public sealed class PostgresPostRepository : IPostRepository
{
    private readonly SocialDbContext _db;

    public PostgresPostRepository(SocialDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(Post post, IReadOnlyList<string> taggedUserIds, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => AddInTransactionAsync(post, taggedUserIds, c), ct);
    }

    public Task<Post?> GetAsync(Guid postId, CancellationToken ct)
    {
        return _db.Posts.AsNoTracking().FirstOrDefaultAsync(p => p.Id == postId, ct);
    }

    public Task<bool> IsTaggedAsync(Guid postId, string userId, CancellationToken ct)
    {
        return _db.Tags.AnyAsync(t => t.PostId == postId && t.UserId == userId, ct);
    }

    public async Task<bool> RemoveTagAsync(Guid postId, string userId, CancellationToken ct)
    {
        return await _db.Tags.Where(t => t.PostId == postId && t.UserId == userId).ExecuteDeleteAsync(ct) > 0;
    }

    public async Task<IReadOnlyList<PostTag>> ListTagsAsync(IReadOnlyList<Guid> postIds, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        return await _db.Tags.AsNoTracking().Where(t => postIds.Contains(t.PostId) && !hiddenUserIds.Contains(t.UserId)).OrderBy(t => t.UserId).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<PostStats>> ListStatsAsync(IReadOnlyList<Guid> postIds, string viewerId, IReadOnlyList<string> hiddenUserIds, CancellationToken ct)
    {
        return await _db.Posts
            .Where(p => postIds.Contains(p.Id))
            .Select(p => new PostStats(
                p.Id,
                _db.Likes.Count(l => l.PostId == p.Id),
                _db.Comments.Count(c => c.PostId == p.Id && !hiddenUserIds.Contains(c.AuthorId)),
                _db.Likes.Any(l => l.PostId == p.Id && l.UserId == viewerId)))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Post>> ListByAuthorAsync(string authorId, PostCursor? before, int limit, CancellationToken ct)
    {
        var query = Before(_db.Posts.AsNoTracking().Where(p => p.AuthorId == authorId), before);
        return await Newest(query).Take(limit).ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Post>> ListFeedAsync(IReadOnlyList<string> authorIds, string viewerId, IReadOnlyList<string> hiddenUserIds, PostCursor? before, int limit, CancellationToken ct)
    {
        var query = _db.Posts.AsNoTracking()
            .Where(p => !hiddenUserIds.Contains(p.AuthorId))
            .Where(p => authorIds.Contains(p.AuthorId) || _db.Tags.Any(t => t.PostId == p.Id && t.UserId == viewerId));
        return await Newest(Before(query, before)).Take(limit).ToListAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid postId, string authorId, CancellationToken ct)
    {
        var deleted = await _db.Posts.Where(p => p.Id == postId && p.AuthorId == authorId).ExecuteDeleteAsync(ct);
        return deleted == 1;
    }

    public async Task<DeletedUserPosts> DeleteUserAsync(string userId, CancellationToken ct)
    {
        var postIds = await _db.Posts.Where(p => p.AuthorId == userId).Select(p => p.Id).ToListAsync(ct);
        var tags = await _db.Tags.Where(t => t.UserId == userId).ExecuteDeleteAsync(ct);
        var posts = await _db.Posts.Where(p => p.AuthorId == userId).ExecuteDeleteAsync(ct);
        return new DeletedUserPosts(posts, tags, postIds);
    }

    private static IQueryable<Post> Before(IQueryable<Post> query, PostCursor? before)
    {
        if (before is null)
        {
            return query;
        }

        return query.Where(p => EF.Functions.LessThan(ValueTuple.Create(p.CreatedAt, p.Id), ValueTuple.Create(before.At, before.Id)));
    }

    private static IQueryable<Post> Newest(IQueryable<Post> query)
    {
        return query.OrderByDescending(p => p.CreatedAt).ThenByDescending(p => p.Id);
    }

    private async Task<bool> AddInTransactionAsync(Post post, IReadOnlyList<string> taggedUserIds, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        if (await _db.Posts.AnyAsync(p => p.Id == post.Id, ct))
        {
            return false;
        }

        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        _db.Posts.Add(post);
        foreach (var userId in taggedUserIds)
        {
            _db.Tags.Add(PostTag.Create(post.Id, userId));
        }

        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException ex) when (ex.IsUniqueViolation())
        {
            // The same post sent twice at once: the other call created it.
            _db.ChangeTracker.Clear();
            return false;
        }

        await transaction.CommitAsync(ct);
        _db.ChangeTracker.Clear();
        return true;
    }
}
