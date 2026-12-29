using WineMatch.Api.Models.Profiles;

namespace WineMatch.Api.SubServices.INT;

public interface IModerationEventsSubService
{
    /// <summary>Tells the author. A broker failure is logged: the content is gone, only the notification is lost.</summary>
    Task ContentRemovedAsync(ReportDto report, DateTimeOffset now, CancellationToken ct);
}
