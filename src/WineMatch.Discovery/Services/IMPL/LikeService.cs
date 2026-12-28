using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.Services.IMPL;

public sealed class LikeService : ILikeService
{
    private readonly ILikeSubService _likes;
    private readonly ILikeEventsSubService _events;
    private readonly TimeProvider _time;

    public LikeService(ILikeSubService likes, ILikeEventsSubService events, TimeProvider time)
    {
        _likes = likes;
        _events = events;
        _time = time;
    }

    public async Task LikeAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        if (await _likes.LikeAsync(fromUserId, toUserId, now, ct))
        {
            await _events.LikedAsync(fromUserId, toUserId, now, ct);
        }
    }

    public async Task UnlikeAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        if (await _likes.UnlikeAsync(fromUserId, toUserId, ct))
        {
            await _events.UnlikedAsync(fromUserId, toUserId, _time.GetUtcNow(), ct);
        }
    }

    public Task<LikeState> GetStateAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        return _likes.GetStateAsync(fromUserId, toUserId, ct);
    }

    public Task<ReceivedLikePage> ListReceivedAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _likes.ListReceivedAsync(userId, PageRequest.Create(page, pageSize), ct);
    }
}
