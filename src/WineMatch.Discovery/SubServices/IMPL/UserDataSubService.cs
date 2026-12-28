using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class UserDataSubService : IUserDataSubService
{
    private readonly ICandidateRepository _candidates;
    private readonly IPoolStateRepository _state;
    private readonly ILikeRepository _likes;

    public UserDataSubService(ICandidateRepository candidates, IPoolStateRepository state, ILikeRepository likes)
    {
        _candidates = candidates;
        _state = state;
        _likes = likes;
    }

    public async Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct)
    {
        var likes = await _likes.DeleteUserDataAsync(userId, ct);
        var (settings, seen) = await _state.DeleteUserDataAsync(userId, ct);
        var candidates = await _candidates.DeleteAsync(userId, ct);
        return new UserDataDeletion(candidates, settings, seen, likes);
    }
}
