using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>A removed chat: its encrypted files leave the storage, the open lists update.</summary>
public sealed class ChatRemovedConsumer : MessageConsumer<ChatRemoved>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-removed";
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
        return services.GetRequiredService<ILiveEventService>().ChatRemovedAsync(message, ct);
    }
}
