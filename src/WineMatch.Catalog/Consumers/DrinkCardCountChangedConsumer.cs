using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using WineMatch.Catalog.Services.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging;
using WineMatch.ServiceDefaults.Options;

namespace WineMatch.Catalog.Consumers;

/// <summary>Keeps the card count of a drink for the order of the catalog by popularity.</summary>
public sealed class DrinkCardCountChangedConsumer : MessageConsumer<DrinkCardCountChanged>
{
    protected override string QueueName
    {
        get
        {
            return "catalog.drink-card-count";
        }
    }

    public DrinkCardCountChangedConsumer(
        IConnection connection,
        IServiceScopeFactory scopeFactory,
        IOptions<MessagingOptions> options,
        TimeProvider time,
        ILogger<DrinkCardCountChangedConsumer> logger) : base(connection, scopeFactory, options, time, logger)
    {
    }

    protected override Task HandleAsync(DrinkCardCountChanged message, IServiceProvider services, CancellationToken ct)
    {
        return services.GetRequiredService<IDrinkPopularityService>().SetCardCountAsync(message.DrinkId, message.Count, message.At, ct);
    }
}
