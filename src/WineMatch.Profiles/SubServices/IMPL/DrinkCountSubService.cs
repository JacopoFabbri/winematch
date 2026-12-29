using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed partial class DrinkCountSubService : IDrinkCountSubService
{
    private readonly IDrinkCountRepository _counts;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<DrinkCountSubService> _logger;

    public DrinkCountSubService(IDrinkCountRepository counts, IMessagePublisher publisher, ILogger<DrinkCountSubService> logger)
    {
        _counts = counts;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task PublishAsync(IReadOnlyCollection<Guid> drinkIds, DateTimeOffset now, CancellationToken ct)
    {
        foreach (var drinkId in drinkIds)
        {
            try
            {
                var count = await _counts.CountAsync(drinkId, ct);
                await _publisher.PublishAsync(new DrinkCardCountChanged(drinkId, count, now), drinkId.ToString(), ct);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                // The change is saved: the daily round publishes the count again.
                LogPublishFailed(ex, drinkId);
            }
        }
    }

    public async Task<int> PublishAllAsync(DateTimeOffset now, CancellationToken ct)
    {
        var counts = await _counts.CountAllAsync(ct);
        foreach (var count in counts)
        {
            await _publisher.PublishAsync(new DrinkCardCountChanged(count.DrinkId, count.Count, now), count.DrinkId.ToString(), ct);
        }

        return counts.Count;
    }

    public Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct)
    {
        return _counts.ListDrinkIdsAsync(userId, ct);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "DrinkCardCountChanged for {DrinkId} not published; the daily round sends it again")]
    private partial void LogPublishFailed(Exception exception, Guid drinkId);
}
