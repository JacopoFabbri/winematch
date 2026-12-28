using WineMatch.Notifications.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed partial class NotificationEventsSubService : INotificationEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<NotificationEventsSubService> _logger;

    public NotificationEventsSubService(IMessagePublisher publisher, ILogger<NotificationEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public async Task CreatedAsync(string userId, Guid notificationId, string type, DateTimeOffset now, CancellationToken ct)
    {
        try
        {
            await _publisher.PublishAsync(new NotificationCreated(userId, notificationId, type, now), notificationId.ToString(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing NotificationCreated failed; the bell updates at the next page load")]
    private partial void LogPublishFailed(Exception exception);
}
