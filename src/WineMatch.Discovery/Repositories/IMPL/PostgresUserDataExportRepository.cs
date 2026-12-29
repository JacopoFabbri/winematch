using Microsoft.EntityFrameworkCore;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;

namespace WineMatch.Discovery.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly DiscoveryDbContext _db;

    public PostgresUserDataExportRepository(DiscoveryDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var settings = await _db.Settings.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        var vector = await _db.Candidates.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId, ct);
        var seen = await _db.Seen.AsNoTracking().Where(s => s.ViewerId == userId).OrderBy(s => s.SeenAt).ToListAsync(ct);
        var given = await _db.Likes.AsNoTracking().Where(l => l.FromUserId == userId).OrderBy(l => l.CreatedAt).ToListAsync(ct);
        // The user sees these likes in the app ("Like ricevuti"), so they are the user's data too.
        var received = await _db.Likes.AsNoTracking().Where(l => l.ToUserId == userId).OrderBy(l => l.CreatedAt).ToListAsync(ct);
        return new UserDataExport(settings, vector, seen, given, received);
    }
}
