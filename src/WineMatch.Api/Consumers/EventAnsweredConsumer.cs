using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>Who answers "Going" enters the group chat of the event, if it is open; who changes the answer leaves it.</summary>
public sealed class EventAnsweredConsumer : MessageConsumer<EventAnswered>
{
    protected override string QueueName
    {
        get
        {
            return "api.event-answered";
        }
    }

    public EventAnsweredConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<EventAnsweredConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(EventAnswered message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<IEventChatService>().FollowAsync(message.EventId, ct);
    }
}
