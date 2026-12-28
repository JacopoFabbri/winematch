using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>A chat that became permanent updates the open lists.</summary>
public sealed class ChatBecamePermanentConsumer : MessageConsumer<ChatBecamePermanent>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-became-permanent";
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
        services.GetRequiredService<ILiveEventService>().ChatBecamePermanent(message);
        return Task.CompletedTask;
    }
}
