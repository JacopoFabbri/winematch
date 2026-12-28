using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Notifications.Consumers;

/// <summary>A chat that expired or was deleted takes its notifications with it.</summary>
public sealed class ChatRemovedConsumer : MessageConsumer<ChatRemoved>
{
    protected override string QueueName
    {
        get
        {
            return "notifications.chat-removed";
        }
    }

    public ChatRemovedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatRemovedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatRemoved message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<INotifyService>().ConversationRemovedAsync(message.ConversationId, message.ParticipantIds, ct);
    }
}
