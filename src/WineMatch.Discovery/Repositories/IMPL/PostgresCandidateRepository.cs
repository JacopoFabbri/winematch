using Microsoft.EntityFrameworkCore;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Discovery.Repositories.IMPL;

public sealed class PostgresCandidateRepository : ICandidateRepository
{
    private readonly DiscoveryDbContext _db;

    public PostgresCandidateRepository(DiscoveryDbContext db)
    {
        _db = db;
    }

    public Task<Candidate?> GetAsync(string userId, CancellationToken ct)
    {
        return _db.Candidates.AsNoTracking().FirstOrDefaultAsync(c => c.UserId == userId, ct);
    }

    public Task<List<Candidate>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        return _db.Candidates.AsNoTracking().Where(c => ids.Contains(c.UserId)).ToListAsync(ct);
    }

    public Task<bool> ExistsAsync(string userId, CancellationToken ct)
    {
        return _db.Candidates.AsNoTracking().AnyAsync(c => c.UserId == userId, ct);
    }

    public Task SaveAsync(Candidate candidate, CancellationToken ct)
    {
        return _db.UpsertAsync(candidate, c => UpdateAsync(candidate, c), ct);
    }

    public Task<int> DeleteAsync(string userId, CancellationToken ct)
    {
        return _db.Candidates.Where(c => c.UserId == userId).ExecuteDeleteAsync(ct);
    }

    public Task<List<Candidate>> FindAsync(CandidateFilter filter, CancellationToken ct)
    {
        return Find(filter).ToListAsync(ct);
    }

    /// <summary>The pool query; a test reads its SQL.</summary>
    internal IQueryable<Candidate> Find(CandidateFilter filter)
    {
        var query = _db.Candidates.AsNoTracking()
            .Where(c => c.UserId != filter.ViewerId)
            .Where(c => c.DrinkCount >= Candidate.MinDrinksToAppear)
            .Where(c => c.BirthDate > filter.BornAfter && c.BirthDate <= filter.BornOnOrBefore);
        if (filter.CountryCode is { } country)
        {
            query = query.Where(c => c.CountryCode == country);
        }

        if (filter.CityOsmId is { } city)
        {
            query = query.Where(c => c.CityOsmId == city);
        }

        if (filter.Genders.Count > 0)
        {
            var genders = filter.Genders.ToArray();
            query = query.Where(c => c.Gender != null && genders.Contains(c.Gender));
        }

        var seen = _db.Seen.Where(s => s.ViewerId == filter.ViewerId);
        return query
            .Where(c => !seen.Any(s => s.SeenUserId == c.UserId))
            .OrderByDescending(c => c.ChangedAt)
            .ThenBy(c => c.UserId)
            .Take(filter.Limit);
    }

    /// <summary>Only from an older change: a late snapshot (sync and consumer racing) never goes back in time.</summary>
    private Task<int> UpdateAsync(Candidate candidate, CancellationToken ct)
    {
        return _db.Candidates
            .Where(c => c.UserId == candidate.UserId && c.ChangedAt <= candidate.ChangedAt)
            .ExecuteUpdateAsync(
                s => s.SetProperty(c => c.CountryCode, candidate.CountryCode)
                    .SetProperty(c => c.CityOsmId, candidate.CityOsmId)
                    .SetProperty(c => c.BirthDate, candidate.BirthDate)
                    .SetProperty(c => c.Gender, candidate.Gender)
                    .SetProperty(c => c.DrinkCount, candidate.DrinkCount)
                    .SetProperty(c => c.FeatureKeys, candidate.FeatureKeys)
                    .SetProperty(c => c.FeatureWeights, candidate.FeatureWeights)
                    .SetProperty(c => c.ChangedAt, candidate.ChangedAt),
                ct);
    }
}
