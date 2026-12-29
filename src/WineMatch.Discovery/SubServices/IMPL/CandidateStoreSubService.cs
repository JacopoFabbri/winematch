using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class CandidateStoreSubService : ICandidateStoreSubService
{
    private readonly ICandidateRepository _candidates;
    private readonly IPoolStateRepository _state;

    public CandidateStoreSubService(ICandidateRepository candidates, IPoolStateRepository state)
    {
        _candidates = candidates;
        _state = state;
    }

    public Task<Candidate?> GetAsync(string userId, CancellationToken ct)
    {
        return _candidates.GetAsync(userId, ct);
    }

    public async Task<IReadOnlyList<Candidate>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        var ids = userIds.Distinct(StringComparer.Ordinal).Take(AffinityRequest.MaxUsers).ToList();
        return ids.Count == 0 ? [] : await _candidates.ListAsync(ids, ct);
    }

    public async Task<Candidate> SaveAsync(ProfileSnapshot snapshot, TasteVector vector, CancellationToken ct)
    {
        var candidate = Candidate.From(snapshot, vector);
        await _candidates.SaveAsync(candidate, ct);
        return candidate;
    }

    public Task DeleteAsync(string userId, CancellationToken ct)
    {
        return _candidates.DeleteAsync(userId, ct);
    }

    public Task<SyncCursor> GetCursorAsync(CancellationToken ct)
    {
        return _state.GetCursorAsync(SyncCursor.ProfilesName, ct);
    }

    public Task SaveCursorAsync(SyncCursor cursor, CancellationToken ct)
    {
        return _state.SaveCursorAsync(cursor, ct);
    }
}
