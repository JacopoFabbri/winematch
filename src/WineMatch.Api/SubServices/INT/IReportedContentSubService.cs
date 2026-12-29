using WineMatch.Api.Models.Moderation;

namespace WineMatch.Api.SubServices.INT;

/// <summary>Reads what a report is about from the service that owns it: the browser only names the content.</summary>
public interface IReportedContentSubService
{
    /// <summary>
    /// The content as <paramref name="reporterId"/> may see it. Throws VALIDATION_FAILED for a malformed id, and the
    /// NOT_FOUND code of the owning service when the content is gone or not visible to the reporter.
    /// </summary>
    Task<ReportedContent> ReadAsync(string reporterId, string targetType, string? targetId, string? parentId, CancellationToken ct);
}
