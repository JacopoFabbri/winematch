using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Tests.Fakes;

public sealed class InMemoryReportRepository : IReportRepository
{
    private readonly object _gate = new();
    private readonly Dictionary<Guid, Report> _reports = [];

    public Task<bool> TryAddAsync(Report report, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_reports.TryAdd(report.Id, report));
        }
    }

    public Task<Report?> FindAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_reports.GetValueOrDefault(id));
        }
    }

    public Task<Report?> FindOpenAsync(string reporterId, ReportTarget targetType, string targetId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_reports.Values.FirstOrDefault(r => r.ReporterId == reporterId && r.TargetType == targetType && r.TargetId == targetId && r.Status == ReportStatus.Open));
        }
    }

    public Task<(IReadOnlyList<Report> Items, int Total)> ListAsync(ReportStatus status, PageRequest page, CancellationToken ct)
    {
        lock (_gate)
        {
            var rows = _reports.Values.Where(r => r.Status == status).OrderBy(r => r.CreatedAt).ThenBy(r => r.Id).ToList();
            IReadOnlyList<Report> items = [.. rows.Skip(page.Skip).Take(page.PageSize)];
            return Task.FromResult((items, rows.Count));
        }
    }

    public Task<bool> ReviewAsync(Guid id, ReportStatus status, string reviewerId, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_reports.TryGetValue(id, out var report) || report.Status != ReportStatus.Open)
            {
                return Task.FromResult(false);
            }

            _reports[id] = report with { Status = status, ReviewedBy = reviewerId, ReviewedAt = now };
            return Task.FromResult(true);
        }
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var ids = _reports.Values.Where(r => r.ReporterId == userId || r.OwnerId == userId).Select(r => r.Id).ToList();
            foreach (var id in ids)
            {
                _reports.Remove(id);
            }

            return Task.FromResult(ids.Count);
        }
    }
}
