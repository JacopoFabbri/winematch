using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>New messages reach the open pages of the participants.</summary>
public sealed class ChatMessageSentConsumer : MessageConsumer<ChatMessageSent>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-message-sent";
        }
    }

    public ChatMessageSentConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatMessageSentConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatMessageSent message, IServiceProvider services, CancellationToken ct)
    {
        services.GetRequiredService<ILiveEventService>().MessageSent(message);
        return Task.CompletedTask;
    }
}
