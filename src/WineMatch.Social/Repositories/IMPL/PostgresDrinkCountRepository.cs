using Microsoft.EntityFrameworkCore;
using WineMatch.Social.Models;
using WineMatch.Social.Repositories.INT;

namespace WineMatch.Social.Repositories.IMPL;

public sealed class PostgresDrinkCountRepository : IDrinkCountRepository
{
    private readonly SocialDbContext _db;

    public PostgresDrinkCountRepository(SocialDbContext db)
    {
        _db = db;
    }

    public Task<int> CountAsync(Guid drinkId, CancellationToken ct)
    {
        return _db.Posts.CountAsync(x => x.DrinkId == drinkId, ct);
    }

    public async Task<IReadOnlyList<DrinkCount>> CountAllAsync(CancellationToken ct)
    {
        return await _db.Posts.AsNoTracking()
            .GroupBy(x => x.DrinkId)
            .Select(g => new DrinkCount(g.Key, g.Count()))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct)
    {
        return await _db.Posts.AsNoTracking().Where(x => x.AuthorId == userId).Select(x => x.DrinkId).Distinct().ToListAsync(ct);
    }
}
