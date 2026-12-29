using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A deleted event takes its notifications with it.</summary>
public sealed class EventDeletedConsumer : MessageConsumer<EventDeleted>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.event-deleted";
        }
    }

    public EventDeletedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<EventDeletedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(EventDeleted message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().EventRemovedAsync(message.EventId, ct);
    }
}
