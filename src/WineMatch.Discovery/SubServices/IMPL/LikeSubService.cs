using Microsoft.AspNetCore.Http;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class LikeSubService : ILikeSubService
{
    private readonly ILikeRepository _likes;
    private readonly ICandidateRepository _candidates;
    private readonly IPoolStateRepository _state;

    public LikeSubService(ILikeRepository likes, ICandidateRepository candidates, IPoolStateRepository state)
    {
        _likes = likes;
        _candidates = candidates;
        _state = state;
    }

    public async Task<bool> LikeAsync(string fromUserId, string toUserId, DateTimeOffset now, CancellationToken ct)
    {
        if (string.Equals(fromUserId, toUserId, StringComparison.Ordinal))
        {
            throw new WineMatchException(ErrorCodes.CannotLikeSelf, "A user cannot like their own taste card.");
        }

        await RequireProfileAsync(fromUserId, ct);
        await RequireProfileAsync(toUserId, ct);
        var added = await _likes.AddAsync(TasteLike.Create(fromUserId, toUserId, now), ct);
        await _state.MarkSeenAsync(fromUserId, [toUserId], now, ct);
        return added;
    }

    public Task<bool> UnlikeAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        return _likes.RemoveAsync(fromUserId, toUserId, ct);
    }

    public async Task<LikeState> GetStateAsync(string fromUserId, string toUserId, CancellationToken ct)
    {
        return new LikeState(await _likes.ExistsAsync(fromUserId, toUserId, ct));
    }

    public Task<ReceivedLikePage> ListReceivedAsync(string userId, PageRequest page, CancellationToken ct)
    {
        return _likes.ListReceivedAsync(userId, page, ct);
    }

    private async Task RequireProfileAsync(string userId, CancellationToken ct)
    {
        if (!await _candidates.ExistsAsync(userId, ct))
        {
            throw new WineMatchException(ErrorCodes.ProfileNotFound, $"User {userId} has no profile.", StatusCodes.Status404NotFound);
        }
    }
}
