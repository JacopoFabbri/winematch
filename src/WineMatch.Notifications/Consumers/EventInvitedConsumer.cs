using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells a user that someone forwarded them an event; an invitation from the pool is already a chat.</summary>
public sealed class EventInvitedConsumer : MessageConsumer<EventInvited>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.event-invited";
        }
    }

    public EventInvitedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<EventInvitedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(EventInvited message, IServiceProvider services, CancellationToken ct)
    {
        if (message.Source != "Forward")
        {
            return Task.CompletedTask;
        }

        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.EventInvited(message.InviteeId, message.InviterId, message.EventId), ct);
    }
}
