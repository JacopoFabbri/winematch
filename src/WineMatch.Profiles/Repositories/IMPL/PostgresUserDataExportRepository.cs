using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresUserDataExportRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var declaration = await _db.AgeDeclarations.AsNoTracking().FirstOrDefaultAsync(d => d.UserId == userId, ct);
        var profile = await _db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);
        var entries = await _db.Entries.AsNoTracking().Where(e => e.UserId == userId).OrderBy(e => e.Category).ThenBy(e => e.Position).ToListAsync(ct);
        var vintages = await _db.Vintages.AsNoTracking().Where(v => v.UserId == userId).OrderBy(v => v.DrinkId).ThenBy(v => v.Year).ToListAsync(ct);
        var follows = await _db.Follows.AsNoTracking().Where(f => f.FollowerId == userId || f.FolloweeId == userId).OrderBy(f => f.CreatedAt).ToListAsync(ct);
        // Only what the user did: who blocked or reported the user is someone else's data.
        var blocks = await _db.Blocks.AsNoTracking().Where(b => b.BlockerId == userId).OrderBy(b => b.CreatedAt).ToListAsync(ct);
        var reports = await _db.Reports.AsNoTracking().Where(r => r.ReporterId == userId).OrderBy(r => r.CreatedAt).ToListAsync(ct);
        var photos = await _db.Photos.AsNoTracking().Where(p => p.UserId == userId).OrderBy(p => p.Position).ToListAsync(ct);
        var suspension = await _db.Suspensions.AsNoTracking().FirstOrDefaultAsync(s => s.UserId == userId, ct);
        return new UserDataExport(declaration, profile, entries, vintages, follows, blocks, reports, photos, suspension?.SuspendedAt);
    }
}
