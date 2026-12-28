using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed partial class FollowEventsSubService : IFollowEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<FollowEventsSubService> _logger;

    public FollowEventsSubService(IMessagePublisher publisher, ILogger<FollowEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public Task RequestedAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new FollowRequested(followerId, followeeId, now), followeeId, ct);
    }

    public Task WithdrawnAsync(string followerId, string followeeId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new FollowRequestWithdrawn(followerId, followeeId, now), followeeId, ct);
    }

    private async Task PublishAsync<T>(T message, string correlationId, CancellationToken ct) where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, correlationId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The follow is saved: only the notification is lost.
            LogPublishFailed(ex, typeof(T).Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "{Message} not published: the notification is lost")]
    private partial void LogPublishFailed(Exception exception, string message);
}
