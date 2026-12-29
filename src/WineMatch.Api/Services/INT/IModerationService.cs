using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>Reports from users and their review by the admins.</summary>
public interface IModerationService
{
    /// <summary>Throws VALIDATION_FAILED (fields) and REPORT_SELF (400). Reporting the same content twice returns the open report.</summary>
    Task<ReportCreatedResult> ReportAsync(string userId, CreateReportV1Request request, CancellationToken ct);

    /// <summary><paramref name="status"/>: Open (default), Dismissed or ActionTaken.</summary>
    Task<ReportPageResult> ListAsync(string? status, int? page, int? pageSize, CancellationToken ct);

    /// <summary>
    /// Throws REPORT_NOT_FOUND (404), REPORT_ALREADY_REVIEWED (409) and, for "Remove" on a profile or a chat,
    /// REPORT_REMOVAL_UNSUPPORTED (409). Content already gone counts as removed.
    /// </summary>
    Task<ReportResult> ReviewAsync(string adminId, Guid reportId, ReviewReportV1Request request, CancellationToken ct);
}
