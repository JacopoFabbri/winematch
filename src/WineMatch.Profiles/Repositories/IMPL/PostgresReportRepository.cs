using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresReportRepository : IReportRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresReportRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(Report report, CancellationToken ct)
    {
        return _db.TryInsertAsync(report, ct);
    }

    public Task<Report?> FindAsync(Guid id, CancellationToken ct)
    {
        return _db.Reports.AsNoTracking().FirstOrDefaultAsync(r => r.Id == id, ct);
    }

    public Task<Report?> FindOpenAsync(string reporterId, ReportTarget targetType, string targetId, CancellationToken ct)
    {
        return _db.Reports.AsNoTracking()
            .FirstOrDefaultAsync(r => r.ReporterId == reporterId && r.TargetType == targetType && r.TargetId == targetId && r.Status == ReportStatus.Open, ct);
    }

    public async Task<(IReadOnlyList<Report> Items, int Total)> ListAsync(ReportStatus status, PageRequest page, CancellationToken ct)
    {
        var query = _db.Reports.AsNoTracking().Where(r => r.Status == status);
        var total = await query.CountAsync(ct);
        var items = await query.OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return (items, total);
    }

    public async Task<bool> ReviewAsync(Guid id, ReportStatus status, string reviewerId, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await _db.Reports
            .Where(r => r.Id == id && r.Status == ReportStatus.Open)
            .ExecuteUpdateAsync(s => s.SetProperty(r => r.Status, status).SetProperty(r => r.ReviewedAt, now).SetProperty(r => r.ReviewedBy, reviewerId), ct);
        return updated == 1;
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Reports.Where(r => r.ReporterId == userId || r.OwnerId == userId).ExecuteDeleteAsync(ct);
    }
}
