using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresProfileRepository : IProfileRepository
{
    private const string LikeEscape = "\\";

    private readonly ProfilesDbContext _db;

    public PostgresProfileRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<Profile?> GetAsync(string userId, CancellationToken ct)
    {
        return _db.Profiles.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);
    }

    public async Task<Profile> SaveAsync(Profile profile, CancellationToken ct)
    {
        await _db.UpsertAsync(profile, c => UpdateAsync(profile, c), ct);
        return await GetAsync(profile.UserId, ct) ?? profile;
    }

    public Task<bool> AddIfMissingAsync(Profile profile, CancellationToken ct)
    {
        return _db.TryInsertAsync(profile, ct);
    }

    public Task<List<Profile>> ListAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        return _db.Profiles.AsNoTracking().Where(p => ids.Contains(p.UserId)).ToListAsync(ct);
    }

    public Task<List<Profile>> SearchByNameAsync(string text, IReadOnlyList<string> excludedUserIds, int limit, CancellationToken ct)
    {
        var excluded = excludedUserIds.ToArray();
        var literal = EscapeLike(text);
        var contains = "%" + literal + "%";
        var starts = literal + "%";
        return _db.Profiles.AsNoTracking()
            .Where(p => EF.Functions.ILike(p.DisplayName, contains, LikeEscape))
            .Where(p => !excluded.Contains(p.UserId) && !_db.Suspensions.Any(s => s.UserId == p.UserId))
            .OrderByDescending(p => EF.Functions.ILike(p.DisplayName, starts, LikeEscape))
            .ThenBy(p => p.DisplayName)
            .ThenBy(p => p.UserId)
            .Take(limit)
            .ToListAsync(ct);
    }

    public Task<List<Profile>> ListChangedAfterAsync(DateTimeOffset changedAt, string userId, int limit, CancellationToken ct)
    {
        return ChangedAfter(changedAt, userId, limit).ToListAsync(ct);
    }

    public async Task<bool> TouchAsync(string userId, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await _db.Profiles.Where(p => p.UserId == userId).ExecuteUpdateAsync(s => s.SetProperty(p => p.ChangedAt, now), ct);
        return updated == 1;
    }

    /// <summary>Keyset page on (ChangedAt, UserId): the index of the same columns serves it.</summary>
    internal IQueryable<Profile> ChangedAfter(DateTimeOffset changedAt, string userId, int limit)
    {
        return _db.Profiles.AsNoTracking()
            .Where(p => EF.Functions.GreaterThan(ValueTuple.Create(p.ChangedAt, p.UserId), ValueTuple.Create(changedAt, userId)))
            .OrderBy(p => p.ChangedAt)
            .ThenBy(p => p.UserId)
            .Take(limit);
    }

    public Task<int> DeleteAsync(string userId, CancellationToken ct)
    {
        return _db.Profiles.Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);
    }

    /// <summary>What the user typed is text, not a pattern: "%" must not list everybody.</summary>
    private static string EscapeLike(string text)
    {
        return text.Replace(LikeEscape, LikeEscape + LikeEscape, StringComparison.Ordinal)
            .Replace("%", LikeEscape + "%", StringComparison.Ordinal)
            .Replace("_", LikeEscape + "_", StringComparison.Ordinal);
    }

    private Task<int> UpdateAsync(Profile profile, CancellationToken ct)
    {
        return _db.Profiles
            .Where(p => p.UserId == profile.UserId)
            .ExecuteUpdateAsync(
                s => s.SetProperty(p => p.DisplayName, profile.DisplayName)
                    .SetProperty(p => p.BirthDate, profile.BirthDate)
                    .SetProperty(p => p.Gender, profile.Gender)
                    .SetProperty(p => p.CityOsmId, profile.CityOsmId)
                    .SetProperty(p => p.CityName, profile.CityName)
                    .SetProperty(p => p.CityRegion, profile.CityRegion)
                    .SetProperty(p => p.CountryCode, profile.CountryCode)
                    .SetProperty(p => p.Latitude, profile.Latitude)
                    .SetProperty(p => p.Longitude, profile.Longitude)
                    .SetProperty(p => p.Bio, profile.Bio)
                    .SetProperty(p => p.UpdatedAt, profile.UpdatedAt)
                    .SetProperty(p => p.ChangedAt, profile.ChangedAt),
                ct);
    }
}
