using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A like taken back removes its notification.</summary>
public sealed class TasteUnlikedConsumer : MessageConsumer<TasteUnliked>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.taste-unliked";
        }
    }

    public TasteUnlikedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<TasteUnlikedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(TasteUnliked message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().RetractAsync(NotifyRequest.LikeReceived(message.TargetId, message.LikerId), ct);
    }
}
