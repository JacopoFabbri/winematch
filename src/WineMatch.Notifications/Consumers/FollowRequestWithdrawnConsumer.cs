using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A request withdrawn or declined removes its notification.</summary>
public sealed class FollowRequestWithdrawnConsumer : MessageConsumer<FollowRequestWithdrawn>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.follow-request-withdrawn";
        }
    }

    public FollowRequestWithdrawnConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<FollowRequestWithdrawnConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(FollowRequestWithdrawn message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().RetractAsync(NotifyRequest.FollowRequested(message.FolloweeId, message.FollowerId), ct);
    }
}
