using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>"New chat from the pool": tells the recipient of the first message.</summary>
public sealed class ChatStartedConsumer : MessageConsumer<ChatStarted>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.chat-started";
        }
    }

    public ChatStartedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatStartedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatStarted message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.ChatStarted(message.RecipientId, message.StartedBy, message.ConversationId), ct);
    }
}
