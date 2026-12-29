using WineMatch.Api.Models.Moderation;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

public interface IModerationV1Mapper
{
    CreateReportDto ToCreate(Guid id, string reporterId, CreateReportV1Request request, ReportedContent content);

    ReportResult ToReport(ReportDto report, IReadOnlyDictionary<string, string> names, IReadOnlySet<string> suspended);
}
