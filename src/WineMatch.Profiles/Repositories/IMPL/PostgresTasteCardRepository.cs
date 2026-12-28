using System.Data;
using Microsoft.EntityFrameworkCore;
using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Profiles.Repositories.IMPL;

public sealed class PostgresTasteCardRepository : ITasteCardRepository
{
    private readonly ProfilesDbContext _db;

    public PostgresTasteCardRepository(ProfilesDbContext db)
    {
        _db = db;
    }

    public async Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, PageRequest page, CancellationToken ct)
    {
        var query = _db.Entries.AsNoTracking().Where(e => e.UserId == userId && e.Category == category);
        var total = await query.CountAsync(ct);
        var entries = await query.OrderBy(e => e.Position).ThenBy(e => e.DrinkId).Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        var views = await WithVintagesAsync(userId, entries, ct);
        return new TasteCardPage(views, page.Page, page.PageSize, total);
    }

    public async Task<TasteEntryView?> GetAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        var entry = await FindAsync(userId, drinkId, ct);
        if (entry is null)
        {
            return null;
        }

        var views = await WithVintagesAsync(userId, [entry], ct);
        return views[0];
    }

    public async Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct)
    {
        var counts = await _db.Entries.AsNoTracking()
            .Where(e => e.UserId == userId)
            .GroupBy(e => e.Category)
            .Select(g => new CategoryCount(g.Key, g.Count()))
            .ToListAsync(ct);
        var byCategory = counts.ToDictionary(CategoryOf, CountOf);
        return new TasteCardSummary(
            byCategory.GetValueOrDefault(DrinkCategory.Wine),
            byCategory.GetValueOrDefault(DrinkCategory.Beer),
            byCategory.GetValueOrDefault(DrinkCategory.Amaro));
    }

    public Task<TasteEntryView?> AddAsync(TasteEntry entry, int? position, CancellationToken ct)
    {
        return InTransactionAsync(c => AddInTransactionAsync(entry, position, c), ct);
    }

    public async Task<bool> UpdateScoreAsync(string userId, Guid drinkId, TasteScore score, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await _db.Entries
            .Where(e => e.UserId == userId && e.DrinkId == drinkId)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Score, score.Score).SetProperty(e => e.Note, score.Note).SetProperty(e => e.UpdatedAt, now), ct);
        return updated == 1;
    }

    public Task<TasteEntryView?> MoveAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct)
    {
        return InTransactionAsync(c => MoveInTransactionAsync(userId, drinkId, position, now, c), ct);
    }

    public Task<bool> RemoveAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return InTransactionAsync(c => RemoveInTransactionAsync(userId, drinkId, c), ct);
    }

    public async Task<bool> SaveVintageAsync(Vintage vintage, CancellationToken ct)
    {
        if (await FindAsync(vintage.UserId, vintage.DrinkId, ct) is null)
        {
            return false;
        }

        try
        {
            await _db.UpsertAsync(vintage, c => UpdateVintageAsync(vintage, c), ct);
            return true;
        }
        catch (DbUpdateException)
        {
            // The entry was removed in between (foreign key): same answer as a missing entry.
            if (await FindAsync(vintage.UserId, vintage.DrinkId, ct) is null)
            {
                return false;
            }

            throw;
        }
    }

    public async Task<bool> AddVintageIfMissingAsync(Vintage vintage, CancellationToken ct)
    {
        if (await FindAsync(vintage.UserId, vintage.DrinkId, ct) is null)
        {
            return false;
        }

        return await _db.TryInsertAsync(vintage, ct);
    }

    public async Task<bool> RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        var deleted = await _db.Vintages.Where(v => v.UserId == userId && v.DrinkId == drinkId && v.Year == year).ExecuteDeleteAsync(ct);
        return deleted == 1;
    }

    public Task<List<RankedDrink>> ListRankedAsync(IReadOnlyList<string> userIds, int? maxPosition, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        var query = _db.Entries.AsNoTracking().Where(e => ids.Contains(e.UserId));
        if (maxPosition is { } max)
        {
            // Positions are 1..n with no gaps in every category: the top n is a filter, not a window function.
            query = query.Where(e => e.Position <= max);
        }

        return query
            .OrderBy(e => e.UserId)
            .ThenBy(e => e.Category)
            .ThenBy(e => e.Position)
            .Select(e => new RankedDrink(e.UserId, e.DrinkId, e.Category, e.Position, e.Score))
            .ToListAsync(ct);
    }

    public Task<List<UserCategoryCount>> CountAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        return _db.Entries.AsNoTracking()
            .Where(e => ids.Contains(e.UserId))
            .GroupBy(e => new { e.UserId, e.Category })
            .Select(g => new UserCategoryCount(g.Key.UserId, g.Key.Category, g.Count()))
            .ToListAsync(ct);
    }

    public async Task<(int Entries, int Vintages)> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var vintages = await _db.Vintages.Where(v => v.UserId == userId).ExecuteDeleteAsync(ct);
        var entries = await _db.Entries.Where(e => e.UserId == userId).ExecuteDeleteAsync(ct);
        return (entries, vintages);
    }

    private async Task<TasteEntryView?> AddInTransactionAsync(TasteEntry entry, int? position, CancellationToken ct)
    {
        if (await FindAsync(entry.UserId, entry.DrinkId, ct) is not null)
        {
            return null;
        }

        var count = await Ranking(entry.UserId, entry.Category).CountAsync(ct);
        var target = Math.Clamp(position ?? count + 1, 1, count + 1);
        await Ranking(entry.UserId, entry.Category)
            .Where(e => e.Position >= target)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Position, e => e.Position + 1), ct);
        var placed = entry with { Position = target };
        if (!await _db.TryInsertAsync(placed, ct))
        {
            return null;
        }

        return placed.ToView([]);
    }

    private async Task<TasteEntryView?> MoveInTransactionAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct)
    {
        var entry = await FindAsync(userId, drinkId, ct);
        if (entry is null)
        {
            return null;
        }

        var count = await Ranking(userId, entry.Category).CountAsync(ct);
        var from = entry.Position;
        var to = Math.Clamp(position, 1, count);
        if (to < from)
        {
            await Ranking(userId, entry.Category)
                .Where(e => e.Position >= to && e.Position < from)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Position, e => e.Position + 1), ct);
        }
        else if (to > from)
        {
            await Ranking(userId, entry.Category)
                .Where(e => e.Position > from && e.Position <= to)
                .ExecuteUpdateAsync(s => s.SetProperty(e => e.Position, e => e.Position - 1), ct);
        }

        await _db.Entries
            .Where(e => e.UserId == userId && e.DrinkId == drinkId)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Position, to).SetProperty(e => e.UpdatedAt, now), ct);
        return await GetAsync(userId, drinkId, ct);
    }

    private async Task<bool> RemoveInTransactionAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        var entry = await FindAsync(userId, drinkId, ct);
        if (entry is null)
        {
            return false;
        }

        await _db.Vintages.Where(v => v.UserId == userId && v.DrinkId == drinkId).ExecuteDeleteAsync(ct);
        await _db.Entries.Where(e => e.UserId == userId && e.DrinkId == drinkId).ExecuteDeleteAsync(ct);
        await Ranking(userId, entry.Category)
            .Where(e => e.Position > entry.Position)
            .ExecuteUpdateAsync(s => s.SetProperty(e => e.Position, e => e.Position - 1), ct);
        return true;
    }

    /// <summary>
    /// Serializable transaction inside the execution strategy: a serialization failure (40001) is transient for
    /// Npgsql, so the whole operation is retried on fresh data.
    /// </summary>
    private Task<T> InTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => RunInTransactionAsync(operation, c), ct);
    }

    private async Task<T> RunInTransactionAsync<T>(Func<CancellationToken, Task<T>> operation, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var result = await operation(ct);
        await transaction.CommitAsync(ct);
        return result;
    }

    private IQueryable<TasteEntry> Ranking(string userId, DrinkCategory category)
    {
        return _db.Entries.Where(e => e.UserId == userId && e.Category == category);
    }

    private Task<TasteEntry?> FindAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        return _db.Entries.AsNoTracking().FirstOrDefaultAsync(e => e.UserId == userId && e.DrinkId == drinkId, ct);
    }

    private Task<int> UpdateVintageAsync(Vintage vintage, CancellationToken ct)
    {
        return _db.Vintages
            .Where(v => v.UserId == vintage.UserId && v.DrinkId == vintage.DrinkId && v.Year == vintage.Year)
            .ExecuteUpdateAsync(s => s.SetProperty(v => v.Score, vintage.Score).SetProperty(v => v.Note, vintage.Note).SetProperty(v => v.UpdatedAt, vintage.UpdatedAt), ct);
    }

    private async Task<IReadOnlyList<TasteEntryView>> WithVintagesAsync(string userId, List<TasteEntry> entries, CancellationToken ct)
    {
        var ids = entries.Select(DrinkIdOf).ToArray();
        var vintages = await _db.Vintages.AsNoTracking()
            .Where(v => v.UserId == userId && ids.Contains(v.DrinkId))
            .OrderByDescending(v => v.Year)
            .ToListAsync(ct);
        var byDrink = vintages.ToLookup(VintageDrinkIdOf);
        var views = new List<TasteEntryView>(entries.Count);
        foreach (var entry in entries)
        {
            views.Add(entry.ToView(byDrink[entry.DrinkId].Select(VintageViewOf).ToList()));
        }

        return views;
    }

    private static Guid DrinkIdOf(TasteEntry entry)
    {
        return entry.DrinkId;
    }

    private static Guid VintageDrinkIdOf(Vintage vintage)
    {
        return vintage.DrinkId;
    }

    private static VintageView VintageViewOf(Vintage vintage)
    {
        return vintage.ToView();
    }

    private static DrinkCategory CategoryOf(CategoryCount count)
    {
        return count.Category;
    }

    private static int CountOf(CategoryCount count)
    {
        return count.Count;
    }
}
