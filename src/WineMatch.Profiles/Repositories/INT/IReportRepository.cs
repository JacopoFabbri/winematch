using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface IReportRepository
{
    /// <summary>False when a report with that id exists already.</summary>
    Task<bool> TryAddAsync(Report report, CancellationToken ct);

    Task<Report?> FindAsync(Guid id, CancellationToken ct);

    /// <summary>The open report of the reporter on that target, if any: reporting twice does not open a second one.</summary>
    Task<Report?> FindOpenAsync(string reporterId, ReportTarget targetType, string targetId, CancellationToken ct);

    /// <summary>Oldest first: the queue of the admins.</summary>
    Task<(IReadOnlyList<Report> Items, int Total)> ListAsync(ReportStatus status, PageRequest page, CancellationToken ct);

    /// <summary>Open to the new status; false when the report was not open any more (another admin was first).</summary>
    Task<bool> ReviewAsync(Guid id, ReportStatus status, string reviewerId, DateTimeOffset now, CancellationToken ct);

    /// <summary>The reports the user made and the ones about the user's content.</summary>
    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
