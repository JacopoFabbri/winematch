using WineMatch.Api.Models.Profiles;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class ModerationEventsSubService : IModerationEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<ModerationEventsSubService> _logger;

    public ModerationEventsSubService(IMessagePublisher publisher, ILogger<ModerationEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task ContentRemovedAsync(ReportDto report, DateTimeOffset now, CancellationToken ct)
    {
        try
        {
            await _publisher.PublishAsync(new ContentRemoved(report.OwnerId, report.TargetType, report.TargetId, now), report.Id.ToString(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, report.Id);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "ContentRemoved of report {ReportId} not published: the author is not notified")]
    private partial void LogPublishFailed(Exception exception, Guid reportId);
}
