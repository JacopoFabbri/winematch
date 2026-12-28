using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>Read receipts on the open pages.</summary>
public sealed class ChatReadConsumer : MessageConsumer<ChatRead>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-read";
        }
    }

    public ChatReadConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatReadConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatRead message, IServiceProvider services, CancellationToken ct)
    {
        services.GetRequiredService<ILiveEventService>().Read(message);
        return Task.CompletedTask;
    }
}
