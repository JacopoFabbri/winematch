using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Discovery.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Discovery.Consumers;

/// <summary>Rebuilds the candidate of the user whose profile or card changed.</summary>
public sealed class ProfileChangedConsumer : MessageConsumer<ProfileChanged>
{
    protected override string QueueName
    {
        get
        {
            return "discovery.profile-changed";
        }
    }

    public ProfileChangedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<ProfileChangedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(ProfileChanged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<ICandidateSyncService>().SyncUserAsync(message.UserId, ct);
    }
}
