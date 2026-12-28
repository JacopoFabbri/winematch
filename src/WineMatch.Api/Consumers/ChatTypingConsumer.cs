using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>"Is typing" on the open pages of the others.</summary>
public sealed class ChatTypingConsumer : MessageConsumer<ChatTyping>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-typing";
        }
    }

    public ChatTypingConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatTypingConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatTyping message, IServiceProvider services, CancellationToken ct)
    {
        services.GetRequiredService<ILiveEventService>().Typing(message);
        return Task.CompletedTask;
    }
}
