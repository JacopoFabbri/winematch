using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class ModerationV1Mapper : IModerationV1Mapper
{
    public CreateReportDto ToCreate(Guid id, string reporterId, CreateReportV1Request request)
    {
        return new CreateReportDto(id, reporterId, request.TargetType!, request.TargetId, request.ParentId, request.OwnerId, request.Reason!, request.Note, request.Excerpt, request.Evidence);
    }

    public ReportResult ToReport(ReportDto report, IReadOnlyDictionary<string, string> names)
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
            report.ReviewedAt);
    }
}
