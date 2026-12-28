using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A deleted post takes its notifications with it.</summary>
public sealed class PostDeletedConsumer : MessageConsumer<PostDeleted>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.post-deleted";
        }
    }

    public PostDeletedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<PostDeletedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(PostDeleted message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().PostRemovedAsync(message.PostId, ct);
    }
}
