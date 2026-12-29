using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>The group chat goes away with its event, whoever deleted it (organizer or moderation); with the account of the organizer, Chat deletes it itself.</summary>
public sealed class EventDeletedConsumer : MessageConsumer<EventDeleted>
{
    protected override string QueueName
    {
        get
        {
            return "api.event-deleted";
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
        return services.GetRequiredService<IEventChatService>().DeleteAsync(message.EventId, ct);
    }
}
