using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresDrinkCountRepository : IDrinkCountRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresDrinkCountRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(Guid drinkId, CancellationToken ct)
    {
        return _db.Entries.CountAsync(x => x.DrinkId == drinkId, ct);
    }

    public async Task<IReadOnlyList<DrinkCount>> CountAllAsync(CancellationToken ct)
    {
        return await _db.Entries.AsNoTracking()
            .GroupBy(x => x.DrinkId)
            .Select(g => new DrinkCount(g.Key, g.Count()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct)
    {
        return await _db.Entries.AsNoTracking().Where(x => x.UserId == userId).Select(x => x.DrinkId).Distinct().ToListAsync(ct);
    }
}
