using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells a user that a friend tagged them in a post.</summary>
public sealed class PostTaggedConsumer : MessageConsumer<PostTagged>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.post-tagged";
        }
    }

    public PostTaggedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<PostTaggedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(PostTagged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.PostTagged(message.TaggedUserId, message.AuthorId, message.PostId), ct);
    }
}
