using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>The bell of the open pages.</summary>
public sealed class NotificationCreatedConsumer : MessageConsumer<NotificationCreated>
{
    protected override string QueueName
    {
        get
        {
            return "api.notification-created";
        }
    }

    public NotificationCreatedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<NotificationCreatedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(NotificationCreated message, IServiceProvider services, CancellationToken ct)
    {
        services.GetRequiredService<ILiveEventService>().NotificationCreated(message);
        return Task.CompletedTask;
    }
}
