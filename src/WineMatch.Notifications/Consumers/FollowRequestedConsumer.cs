using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells a user that someone asked to follow them.</summary>
public sealed class FollowRequestedConsumer : MessageConsumer<FollowRequested>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.follow-requested";
        }
    }

    public FollowRequestedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<FollowRequestedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(FollowRequested message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.FollowRequested(message.FolloweeId, message.FollowerId), ct);
    }
}
