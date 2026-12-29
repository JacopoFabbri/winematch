namespace WineMatch.Profiles.SubServices.INT;

/// <summary>Tells Catalog how many taste cards have a drink (DrinkCardCountChanged, a state event with the whole count).</summary>
public interface IDrinkCountSubService
{
    /// <summary>Counts and publishes each drink; a failed publish is only logged (the daily round sends it again).</summary>
    Task PublishAsync(IReadOnlyCollection<Guid> drinkIds, DateTimeOffset now, CancellationToken ct);

    /// <summary>Every drink with at least one: fills the counts made before and corrects the lost messages.</summary>
    Task<int> PublishAllAsync(DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct);
}
