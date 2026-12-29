using Microsoft.EntityFrameworkCore;
using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Events.Repositories.IMPL;

public sealed class PostgresEventCommentRepository : IEventCommentRepository
{
    private readonly EventsDbContext _db;

    public PostgresEventCommentRepository(EventsDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(EventComment comment, CancellationToken ct)
    {
        return _db.TryInsertAsync(comment, ct);
    }

    public Task<EventComment?> GetAsync(Guid commentId, CancellationToken ct)
    {
        return _db.Comments.AsNoTracking().FirstOrDefaultAsync(c => c.Id == commentId, ct);
    }

    public async Task<(IReadOnlyList<EventComment> Items, int Total)> ListAsync(Guid eventId, PageRequest page, CancellationToken ct)
    {
        var query = _db.Comments.AsNoTracking().Where(c => c.EventId == eventId);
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
