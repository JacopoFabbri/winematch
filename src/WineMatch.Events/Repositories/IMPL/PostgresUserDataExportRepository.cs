using Microsoft.EntityFrameworkCore;
using WineMatch.Events.Models;
using WineMatch.Events.Repositories.INT;

namespace WineMatch.Events.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly EventsDbContext _db;

    public PostgresUserDataExportRepository(EventsDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var events = await _db.Events.AsNoTracking().Where(e => e.OrganizerId == userId).OrderBy(e => e.CreatedAt).ToListAsync(ct);
        var eventIds = await _db.Events.AsNoTracking().Where(e => e.OrganizerId == userId).Select(e => e.Id).ToArrayAsync(ct);
        var photos = await _db.Photos.AsNoTracking().Where(p => eventIds.Contains(p.EventId)).OrderBy(p => p.EventId).ThenBy(p => p.Position).ToListAsync(ct);
        var invitations = await _db.Invitations.AsNoTracking().Where(i => i.InviteeId == userId || i.InviterId == userId).OrderBy(i => i.CreatedAt).ToListAsync(ct);
        var responses = await _db.Responses.AsNoTracking().Where(r => r.UserId == userId).OrderBy(r => r.AnsweredAt).ToListAsync(ct);
        var comments = await _db.Comments.AsNoTracking().Where(c => c.AuthorId == userId).OrderBy(c => c.CreatedAt).ToListAsync(ct);
        var seen = await _db.PoolSeen.AsNoTracking().Where(s => s.UserId == userId).OrderBy(s => s.SeenAt).ToListAsync(ct);
        return new UserDataExport(events, photos, invitations, responses, comments, seen);
    }
}
