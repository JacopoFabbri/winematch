using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells the author of a post that someone commented it.</summary>
public sealed class PostCommentedConsumer : MessageConsumer<PostCommented>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.post-commented";
        }
    }

    public PostCommentedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<PostCommentedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(PostCommented message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.PostCommented(message.AuthorId, message.CommenterId, message.PostId), ct);
    }
}
