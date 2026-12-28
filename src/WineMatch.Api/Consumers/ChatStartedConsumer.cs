using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>A new chat appears in the lists of both users.</summary>
public sealed class ChatStartedConsumer : MessageConsumer<ChatStarted>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-started";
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
        services.GetRequiredService<ILiveEventService>().ChatStarted(message);
        return Task.CompletedTask;
    }
}
