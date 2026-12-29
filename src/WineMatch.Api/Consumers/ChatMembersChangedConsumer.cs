using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Api.Consumers;

/// <summary>People entered or left the chat of an event: the open pages of all of them reload it.</summary>
public sealed class ChatMembersChangedConsumer : MessageConsumer<ChatMembersChanged>
{
    protected override string QueueName
    {
        get
        {
            return "api.chat-members-changed";
        }
    }

    public ChatMembersChangedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ChatMembersChangedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ChatMembersChanged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<ILiveEventService>().ChatMembersChangedAsync(message, ct);
    }
}
