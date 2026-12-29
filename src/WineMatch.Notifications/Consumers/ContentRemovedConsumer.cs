using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells an author that an admin removed their content.</summary>
public sealed class ContentRemovedConsumer : MessageConsumer<ContentRemoved>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.content-removed";
        }
    }

    public ContentRemovedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ContentRemovedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ContentRemoved message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.ContentRemoved(message.UserId, message.ContentType, message.ContentId), ct);
    }
}
