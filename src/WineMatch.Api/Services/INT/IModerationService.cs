using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>Reports from users and their review by the admins.</summary>
public interface IModerationService
{
    /// <summary>
    /// Owner and excerpt are read from the owning service, never taken from the browser. Throws VALIDATION_FAILED
    /// (fields), REPORT_SELF (400) and the NOT_FOUND code of the content when the reporter cannot see it. Reporting the
    /// same content twice returns the open report.
    /// </summary>
    Task<ReportCreatedResult> ReportAsync(string userId, CreateReportV1Request request, CancellationToken ct);

    /// <summary><paramref name="status"/>: Open (default), Dismissed or ActionTaken.</summary>
    Task<ReportPageResult> ListAsync(string? status, int? page, int? pageSize, CancellationToken ct);

    /// <summary>
    /// Throws REPORT_NOT_FOUND (404), REPORT_ALREADY_REVIEWED (409) and, for "Remove" on a profile or a chat,
    /// REPORT_REMOVAL_UNSUPPORTED (409). Content already gone counts as removed.
    /// "Remove" also notifies the author.
    /// </summary>
    Task<ReportResult> ReviewAsync(string adminId, Guid reportId, ReviewReportV1Request request, CancellationToken ct);

    /// <summary>
    /// Closes the account to everything but logout, export and deletion, and takes the user role away. Idempotent.
    /// Throws SUSPEND_SELF (400) and IDENTITY_UNAVAILABLE (503, checked before saving anything).
    /// </summary>
    Task SuspendAsync(string adminId, string userId, CancellationToken ct);

    /// <summary>Opens the account again, with the role if the user had declared being 18+. Idempotent. Throws IDENTITY_UNAVAILABLE (503).</summary>
    Task ReactivateAsync(string adminId, string userId, CancellationToken ct);
}
