using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells the organizer of an event that someone commented it.</summary>
public sealed class EventCommentedConsumer : MessageConsumer<EventCommented>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.event-commented";
        }
    }

    public EventCommentedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<EventCommentedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(EventCommented message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.EventCommented(message.OrganizerId, message.AuthorId, message.EventId), ct);
    }
}
