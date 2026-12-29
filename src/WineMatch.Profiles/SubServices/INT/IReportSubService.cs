using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Reports and their review.</summary>
public interface IReportSubService
{
    /// <summary>
    /// Opens the report, or returns the open one of the same reporter on the same target (and the stored one for a
    /// repeated id). Throws VALIDATION_FAILED with the fields and REPORT_SELF (400) for one's own content.
    /// </summary>
    Task<Report> OpenAsync(CreateReportRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws REPORT_NOT_FOUND (404).</summary>
    Task<Report> GetAsync(Guid id, CancellationToken ct);

    Task<ReportPage> ListAsync(ReportStatus status, PageRequest page, CancellationToken ct);

    /// <summary>Throws REPORT_NOT_FOUND (404) and REPORT_ALREADY_REVIEWED (409).</summary>
    Task<Report> ReviewAsync(Guid id, ReviewReportRequest request, DateTimeOffset now, CancellationToken ct);
}
