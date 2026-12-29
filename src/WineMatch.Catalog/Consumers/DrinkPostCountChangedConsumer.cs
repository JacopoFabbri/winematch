using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Catalog.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Catalog.Consumers;

/// <summary>Keeps the post count of a drink for the order of the catalog by popularity.</summary>
public sealed class DrinkPostCountChangedConsumer : MessageConsumer<DrinkPostCountChanged>
{
    protected override string QueueName
    {
        get
        {
            return "catalog.drink-post-count";
        }
    }

    public DrinkPostCountChangedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<DrinkPostCountChangedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(DrinkPostCountChanged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<IDrinkPopularityService>().SetPostCountAsync(message.DrinkId, message.Count, message.At, ct);
    }
}
