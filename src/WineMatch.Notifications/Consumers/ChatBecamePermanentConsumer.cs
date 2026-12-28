using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>Tells who started the chat that the other person replied.</summary>
public sealed class ChatBecamePermanentConsumer : MessageConsumer<ChatBecamePermanent>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.chat-became-permanent";
        }
    }

    public ChatBecamePermanentConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatBecamePermanentConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatBecamePermanent message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().NotifyAsync(NotifyRequest.ChatBecamePermanent(message.StartedBy, message.RepliedBy, message.ConversationId), ct);
    }
}
