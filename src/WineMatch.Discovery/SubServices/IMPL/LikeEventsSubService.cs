using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed partial class LikeEventsSubService : ILikeEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<LikeEventsSubService> _logger;

    public LikeEventsSubService(IMessagePublisher publisher, ILogger<LikeEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public Task LikedAsync(string likerId, string targetId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new TasteLiked(likerId, targetId, now), likerId, ct);
    }

    public Task UnlikedAsync(string likerId, string targetId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new TasteUnliked(likerId, targetId, now), likerId, ct);
    }

    private async Task PublishAsync<T>(T message, string correlationId, CancellationToken ct)
        where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, correlationId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, typeof(T).Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing {MessageType} failed; the like is saved without its notification")]
    private partial void LogPublishFailed(Exception exception, string messageType);
}
