using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Who takes themselves off a post no longer has the notification of the tag.</summary>
public sealed class PostUntaggedConsumer : MessageConsumer<PostUntagged>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.post-untagged";
        }
    }

    public PostUntaggedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<PostUntaggedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(PostUntagged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().RetractAsync(NotifyRequest.PostTagged(message.TaggedUserId, message.AuthorId, message.PostId), ct);
    }
}
