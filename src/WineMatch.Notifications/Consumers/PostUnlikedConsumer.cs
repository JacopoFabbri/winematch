using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A like taken back removes its notification.</summary>
public sealed class PostUnlikedConsumer : MessageConsumer<PostUnliked>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.post-unliked";
        }
    }

    public PostUnlikedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<PostUnlikedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(PostUnliked message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().RetractAsync(NotifyRequest.PostLiked(message.AuthorId, message.LikerId, message.PostId), ct);
    }
}
