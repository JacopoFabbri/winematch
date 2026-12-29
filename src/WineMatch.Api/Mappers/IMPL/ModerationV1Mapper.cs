using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Moderation;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class ModerationV1Mapper : IModerationV1Mapper
{
    private const string ChatTarget = "Chat";

    public CreateReportDto ToCreate(Guid id, string reporterId, CreateReportV1Request request, ReportedContent content)
    {
        // Only a chat has evidence: the server cannot read it, every other text comes from the owning service.
        var evidence = request.TargetType == ChatTarget ? request.Evidence : null;
        return new CreateReportDto(id, reporterId, request.TargetType!, content.TargetId, content.ParentId, content.OwnerId, request.Reason!, request.Note, content.Excerpt, evidence);
    }

    public ReportResult ToReport(ReportDto report, IReadOnlyDictionary<string, string> names, IReadOnlySet<string> suspended)
    {
        return new ReportResult(
            report.Id,
            report.ReporterId,
            names.GetValueOrDefault(report.ReporterId),
            report.TargetType,
            report.TargetId,
            report.ParentId,
            report.OwnerId,
            names.GetValueOrDefault(report.OwnerId),
            report.Reason,
            report.Note,
            report.Excerpt,
            report.Evidence,
            report.Status,
            report.CreatedAt,
            report.ReviewedAt,
            suspended.Contains(report.OwnerId));
    }
}
