using WineMatch.ServiceDefaults.Models;
using Microsoft.EntityFrameworkCore;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Catalog.Repositories.IMPL;

public sealed class PostgresDrinkRepository : IDrinkRepository
{
    private readonly CatalogDbContext _db;

    public PostgresDrinkRepository(CatalogDbContext db)
    {
        _db = db;
    }

    public async Task<Drink> AddAsync(Drink drink, CancellationToken ct)
    {
        if (await _db.TryInsertAsync(drink, ct))
        {
            return drink;
        }

        return await GetAsync(drink.Id, ct) ?? drink;
    }

    public Task<Drink?> GetAsync(Guid id, CancellationToken ct)
    {
        return _db.Drinks.AsNoTracking().FirstOrDefaultAsync(d => d.Id == id, ct);
    }

    public async Task<IReadOnlyList<Drink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        var array = ids.ToArray();
        return await _db.Drinks.AsNoTracking().Where(d => array.Contains(d.Id)).ToListAsync(ct);
    }

    public Task<DrinkPage> SearchApprovedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return ToPageAsync(SearchQuery(text, category), page, ct);
    }

    public Task<DrinkPage> ListApprovedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        var query = Approved(category).OrderBy(d => d.Name).ThenBy(d => d.Id);
        return ToPageAsync(query, page, ct);
    }

    public Task<DrinkPage> ListByStatusAsync(DrinkStatus status, PageRequest page, CancellationToken ct)
    {
        var query = _db.Drinks.AsNoTracking().Where(d => d.Status == status).OrderBy(d => d.CreatedAt).ThenBy(d => d.Id);
        return ToPageAsync(query, page, ct);
    }

    public Task<DrinkPage> ListProposedByAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var query = _db.Drinks.AsNoTracking().Where(d => d.ProposedBy == userId).OrderByDescending(d => d.CreatedAt).ThenBy(d => d.Id);
        return ToPageAsync(query, page, ct);
    }

    public async Task<bool> TryReviewAsync(Guid id, DrinkStatus status, DateTimeOffset now, CancellationToken ct)
    {
        var updated = await _db.Drinks
            .Where(d => d.Id == id && d.Status == DrinkStatus.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.Status, status).SetProperty(d => d.ReviewedAt, now), ct);
        return updated == 1;
    }

    public async Task<int> AddMissingAsync(IReadOnlyList<Drink> drinks, CancellationToken ct)
    {
        var ids = drinks.Select(IdOf).ToArray();
        var present = await _db.Drinks.AsNoTracking().Where(d => ids.Contains(d.Id)).Select(d => d.Id).ToListAsync(ct);
        var known = present.ToHashSet();
        var inserted = 0;
        foreach (var drink in drinks)
        {
            if (known.Contains(drink.Id))
            {
                continue;
            }

            if (await _db.TryInsertAsync(drink, ct))
            {
                inserted++;
            }
        }

        return inserted;
    }

    public async Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var deleted = await _db.Drinks
            .Where(d => d.ProposedBy == userId && d.Status != DrinkStatus.Approved)
            .ExecuteDeleteAsync(ct);
        var anonymized = await _db.Drinks
            .Where(d => d.ProposedBy == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.ProposedBy, (string?)null), ct);
        return new UserDataDeletion(deleted, anonymized);
    }

    /// <summary>
    /// Contains (LIKE, exact substring) or resembles a word of the text (pg_trgm <c>&lt;%</c>, word similarity: plain
    /// similarity compares the query with the whole text and a short query never reaches the threshold). Both are
    /// answered by the GIN trigram index.
    /// </summary>
    internal IQueryable<Drink> SearchQuery(string text, DrinkCategory? category)
    {
        var pattern = "%" + text + "%";
        return Approved(category)
            .Where(d => EF.Functions.Like(d.SearchText, pattern) || EF.Functions.TrigramsAreWordSimilar(text, d.SearchText))
            .OrderByDescending(d => EF.Functions.Like(d.SearchText, pattern))
            .ThenByDescending(d => EF.Functions.TrigramsWordSimilarity(text, d.SearchText))
            .ThenBy(d => d.Name)
            .ThenBy(d => d.Id);
    }

    private IQueryable<Drink> Approved(DrinkCategory? category)
    {
        var query = _db.Drinks.AsNoTracking().Where(d => d.Status == DrinkStatus.Approved);
        if (category is { } value)
        {
            query = query.Where(d => d.Category == value);
        }

        return query;
    }

    private static async Task<DrinkPage> ToPageAsync(IQueryable<Drink> query, PageRequest page, CancellationToken ct)
    {
        var total = await query.CountAsync(ct);
        var items = await query.Skip(page.Skip).Take(page.PageSize).ToListAsync(ct);
        return DrinkPage.Create(items.Select(ViewOf).ToList(), page, total);
    }

    private static Guid IdOf(Drink drink)
    {
        return drink.Id;
    }

    private static DrinkView ViewOf(Drink drink)
    {
        return drink.ToView();
    }
}
