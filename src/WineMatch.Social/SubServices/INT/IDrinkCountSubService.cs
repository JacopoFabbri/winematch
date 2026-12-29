namespace WineMatch.Social.SubServices.INT;

/// <summary>Tells Catalog how many tasting posts have a drink (DrinkPostCountChanged, a state event with the whole count).</summary>
public interface IDrinkCountSubService
{
    /// <summary>Counts and publishes each drink; a failed publish is only logged (the daily round sends it again).</summary>
    Task PublishAsync(IReadOnlyCollection<Guid> drinkIds, DateTimeOffset now, CancellationToken ct);

    /// <summary>Every drink with at least one: fills the counts made before and corrects the lost messages.</summary>
    Task<int> PublishAllAsync(DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct);
}
