using WineMatch.Social.Services.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.Services.IMPL;

public sealed class DrinkCountService : IDrinkCountService
{
    private readonly IDrinkCountSubService _counts;
    private readonly TimeProvider _time;

    public DrinkCountService(IDrinkCountSubService counts, TimeProvider time)
    {
        _counts = counts;
        _time = time;
    }

    public Task<int> PublishAllAsync(CancellationToken ct)
    {
        return _counts.PublishAllAsync(_time.GetUtcNow(), ct);
    }
}
