using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;

namespace WineMatch.Discovery.Tests.Fakes;

/// <summary>Same rules as the PostgreSQL repository; the seen rows come from the shared pool state.</summary>
public sealed class InMemoryCandidateRepository : ICandidateRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, Candidate> _candidates = new(StringComparer.Ordinal);
    private readonly InMemoryPoolStateRepository _state;

    public InMemoryCandidateRepository(InMemoryPoolStateRepository state)
    {
        _state = state;
    }

    public Task<Candidate?> GetAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_candidates.GetValueOrDefault(userId));
        }
    }

    public Task<List<Candidate>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(userIds.Where(_candidates.ContainsKey).Select(id => _candidates[id]).ToList());
        }
    }

    public Task<bool> ExistsAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_candidates.ContainsKey(userId));
        }
    }

    public Task SaveAsync(Candidate candidate, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_candidates.TryGetValue(candidate.UserId, out var old) || old.ChangedAt <= candidate.ChangedAt)
            {
                _candidates[candidate.UserId] = candidate;
            }

            return Task.CompletedTask;
        }
    }

    public Task<int> DeleteAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_candidates.Remove(userId) ? 1 : 0);
        }
    }

    public Task<List<Candidate>> FindAsync(CandidateFilter filter, CancellationToken ct)
    {
        var seen = _state.SeenBy(filter.ViewerId);
        lock (_gate)
        {
            var found = _candidates.Values
                .Where(c => c.UserId != filter.ViewerId && c.DrinkCount >= Candidate.MinDrinksToAppear)
                .Where(c => c.BirthDate > filter.BornAfter && c.BirthDate <= filter.BornOnOrBefore)
                .Where(c => filter.CountryCode is null || c.CountryCode == filter.CountryCode)
                .Where(c => filter.CityOsmId is null || c.CityOsmId == filter.CityOsmId)
                .Where(c => filter.Genders.Count == 0 || (c.Gender is not null && filter.Genders.Contains(c.Gender)))
                .Where(c => !seen.Contains(c.UserId))
                .OrderByDescending(c => c.ChangedAt)
                .ThenBy(c => c.UserId, StringComparer.Ordinal)
                .Take(filter.Limit)
                .ToList();
            return Task.FromResult(found);
        }
    }
}
