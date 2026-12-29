using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Profiles.Tests.Fakes;

/// <summary>Same ranking rules as the PostgreSQL repository (dense positions, clamped targets), under one lock.</summary>
public sealed class InMemoryTasteCardRepository : ITasteCardRepository, IDrinkCountRepository
{
    private readonly Lock _gate = new();
    private readonly List<TasteEntry> _entries = [];
    private readonly List<Vintage> _vintages = [];

    public Task<TasteCardPage> ListAsync(string userId, DrinkCategory category, PageRequest page, CancellationToken ct)
    {
        lock (_gate)
        {
            var ranking = Ranking(userId, category);
            var items = ranking.Skip(page.Skip).Take(page.PageSize).Select(View).ToList();
            return Task.FromResult(new TasteCardPage(items, page.Page, page.PageSize, ranking.Count));
        }
    }

    public Task<TasteEntryView?> GetAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_gate)
        {
            var entry = Find(userId, drinkId);
            return Task.FromResult(entry is null ? null : View(entry));
        }
    }

    public Task<TasteCardSummary> SummaryAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(new TasteCardSummary(
                Ranking(userId, DrinkCategory.Wine).Count,
                Ranking(userId, DrinkCategory.Beer).Count,
                Ranking(userId, DrinkCategory.Amaro).Count));
        }
    }

    public Task<TasteEntryView?> AddAsync(TasteEntry entry, int? position, CancellationToken ct)
    {
        lock (_gate)
        {
            if (Find(entry.UserId, entry.DrinkId) is not null)
            {
                return Task.FromResult<TasteEntryView?>(null);
            }

            var ranking = Ranking(entry.UserId, entry.Category);
            var target = Math.Clamp(position ?? ranking.Count + 1, 1, ranking.Count + 1);
            ranking.Insert(target - 1, entry);
            Renumber(entry.UserId, ranking);
            return Task.FromResult<TasteEntryView?>(View(Find(entry.UserId, entry.DrinkId)!));
        }
    }

    public Task<bool> UpdateScoreAsync(string userId, Guid drinkId, TasteScore score, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            var entry = Find(userId, drinkId);
            if (entry is null)
            {
                return Task.FromResult(false);
            }

            Replace(entry, entry with { Score = score.Score, Note = score.Note, UpdatedAt = now });
            return Task.FromResult(true);
        }
    }

    public Task<TasteEntryView?> MoveAsync(string userId, Guid drinkId, int position, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            var entry = Find(userId, drinkId);
            if (entry is null)
            {
                return Task.FromResult<TasteEntryView?>(null);
            }

            var ranking = Ranking(userId, entry.Category);
            ranking.Remove(entry);
            ranking.Insert(Math.Clamp(position, 1, ranking.Count + 1) - 1, entry);
            Renumber(userId, ranking);
            return Task.FromResult<TasteEntryView?>(View(Find(userId, drinkId)!));
        }
    }

    public Task<bool> RemoveAsync(string userId, Guid drinkId, CancellationToken ct)
    {
        lock (_gate)
        {
            var entry = Find(userId, drinkId);
            if (entry is null)
            {
                return Task.FromResult(false);
            }

            var ranking = Ranking(userId, entry.Category);
            ranking.Remove(entry);
            _vintages.RemoveAll(v => v.UserId == userId && v.DrinkId == drinkId);
            Renumber(userId, ranking);
            _entries.RemoveAll(e => e.UserId == userId && e.DrinkId == drinkId);
            return Task.FromResult(true);
        }
    }

    public Task<bool> SaveVintageAsync(Vintage vintage, CancellationToken ct)
    {
        lock (_gate)
        {
            if (Find(vintage.UserId, vintage.DrinkId) is null)
            {
                return Task.FromResult(false);
            }

            _vintages.RemoveAll(v => v.UserId == vintage.UserId && v.DrinkId == vintage.DrinkId && v.Year == vintage.Year);
            _vintages.Add(vintage);
            return Task.FromResult(true);
        }
    }

    public Task<bool> AddVintageIfMissingAsync(Vintage vintage, CancellationToken ct)
    {
        lock (_gate)
        {
            if (Find(vintage.UserId, vintage.DrinkId) is null || _vintages.Exists(v => v.UserId == vintage.UserId && v.DrinkId == vintage.DrinkId && v.Year == vintage.Year))
            {
                return Task.FromResult(false);
            }

            _vintages.Add(vintage);
            return Task.FromResult(true);
        }
    }

    public Task<bool> RemoveVintageAsync(string userId, Guid drinkId, int year, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_vintages.RemoveAll(v => v.UserId == userId && v.DrinkId == drinkId && v.Year == year) == 1);
        }
    }

    public Task<List<RankedDrink>> ListRankedAsync(IReadOnlyList<string> userIds, int? maxPosition, CancellationToken ct)
    {
        lock (_gate)
        {
            var ranked = _entries
                .Where(e => userIds.Contains(e.UserId) && (maxPosition is null || e.Position <= maxPosition))
                .OrderBy(e => e.UserId, StringComparer.Ordinal)
                .ThenBy(e => e.Category)
                .ThenBy(e => e.Position)
                .Select(e => new RankedDrink(e.UserId, e.DrinkId, e.Category, e.Position, e.Score))
                .ToList();
            return Task.FromResult(ranked);
        }
    }

    public Task<List<UserCategoryCount>> CountAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        lock (_gate)
        {
            var counts = _entries
                .Where(e => userIds.Contains(e.UserId))
                .GroupBy(e => (e.UserId, e.Category))
                .Select(g => new UserCategoryCount(g.Key.UserId, g.Key.Category, g.Count()))
                .ToList();
            return Task.FromResult(counts);
        }
    }

    public Task<(int Entries, int Vintages)> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var vintages = _vintages.RemoveAll(v => v.UserId == userId);
            var entries = _entries.RemoveAll(e => e.UserId == userId);
            return Task.FromResult((entries, vintages));
        }
    }

    private List<TasteEntry> Ranking(string userId, DrinkCategory category)
    {
        return _entries.Where(e => e.UserId == userId && e.Category == category).OrderBy(e => e.Position).ToList();
    }

    private void Renumber(string userId, List<TasteEntry> ranking)
    {
        for (var i = 0; i < ranking.Count; i++)
        {
            var current = Find(userId, ranking[i].DrinkId);
            var renumbered = ranking[i] with { Position = i + 1 };
            if (current is null)
            {
                _entries.Add(renumbered);
            }
            else
            {
                Replace(current, renumbered);
            }
        }
    }

    private TasteEntry? Find(string userId, Guid drinkId)
    {
        return _entries.Find(e => e.UserId == userId && e.DrinkId == drinkId);
    }

    private void Replace(TasteEntry old, TasteEntry updated)
    {
        _entries[_entries.IndexOf(old)] = updated;
    }

    private TasteEntryView View(TasteEntry entry)
    {
        var vintages = _vintages.Where(v => v.UserId == entry.UserId && v.DrinkId == entry.DrinkId).OrderByDescending(v => v.Year).Select(v => v.ToView()).ToList();
        return entry.ToView(vintages);
    }

    public Task<int> CountAsync(Guid drinkId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_entries.Count(x => x.DrinkId == drinkId));
        }
    }

    public Task<IReadOnlyList<DrinkCount>> CountAllAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<DrinkCount> counts = [.. _entries.GroupBy(x => x.DrinkId).Select(g => new DrinkCount(g.Key, g.Count()))];
            return Task.FromResult(counts);
        }
    }

    public Task<IReadOnlyList<Guid>> ListDrinkIdsAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<Guid> ids = [.. _entries.Where(x => x.UserId == userId).Select(x => x.DrinkId).Distinct()];
            return Task.FromResult(ids);
        }
    }
}
