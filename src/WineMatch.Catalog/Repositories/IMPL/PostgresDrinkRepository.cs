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

    public Task<DrinkPage> SearchListedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return ToPageAsync(SearchQuery(text, category), page, ct);
    }

    public Task<DrinkPage> ListListedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        var query = Listed(category).OrderBy(d => d.Name).ThenBy(d => d.Id);
        return ToPageAsync(query, page, ct);
    }

    public Task<DrinkPage> ListByStatusAsync(DrinkStatus status, ReviewOrigin? origin, PageRequest page, CancellationToken ct)
    {
        var query = _db.Drinks.AsNoTracking().Where(d => d.Status == status);
        if (origin == ReviewOrigin.User)
        {
            query = query.Where(d => d.Source == DrinkSource.User);
        }
        else if (origin == ReviewOrigin.Import)
        {
            query = query.Where(d => d.Source == DrinkSource.OpenFoodFacts || d.Source == DrinkSource.Wikidata);
        }

        return ToPageAsync(query.OrderBy(d => d.CreatedAt).ThenBy(d => d.Id), page, ct);
    }

    public async Task<int> AddImportedAsync(IReadOnlyList<Drink> drinks, CancellationToken ct)
    {
        var externalIds = drinks.Select(ExternalIdOf).ToArray();
        var keys = drinks.Select(DedupKeyOf).Distinct().ToArray();
        var knownIds = (await _db.Drinks.AsNoTracking()
            .Where(d => d.ExternalId != null && externalIds.Contains(d.ExternalId))
            .Select(d => d.ExternalId!)
            .ToListAsync(ct)).ToHashSet(StringComparer.Ordinal);
        var knownKeys = (await _db.Drinks.AsNoTracking()
            .Where(d => keys.Contains(d.DedupKey))
            .Select(d => new DrinkKey(d.Category, d.DedupKey))
            .ToListAsync(ct)).Select(KeyTextOf).ToHashSet(StringComparer.Ordinal);

        var inserted = 0;
        foreach (var drink in drinks)
        {
            var key = new DrinkKey(drink.Category, drink.DedupKey).Text;
            if (knownIds.Contains(drink.ExternalId!) || knownKeys.Contains(key))
            {
                continue;
            }

            knownIds.Add(drink.ExternalId!);
            knownKeys.Add(key);
            if (await _db.TryInsertAsync(drink, ct))
            {
                inserted++;
            }
        }

        return inserted;
    }

    public async Task<IReadOnlyList<Drink>> ListPendingImagesAsync(int limit, CancellationToken ct)
    {
        return await _db.Drinks.AsNoTracking()
            .Where(d => d.ImageState == LabelImageState.Pending && d.ImageSourceUrl != null && d.Status != DrinkStatus.Rejected)
            .OrderBy(d => d.ImageAttempts)
            .ThenBy(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<LabelImageChange?> SetImageAsync(Guid id, Guid imageId, bool fromUser, CancellationToken ct)
    {
        var current = await _db.Drinks.AsNoTracking().Where(d => d.Id == id).Select(d => new { d.ImageId, d.ImageState }).FirstOrDefaultAsync(ct);
        if (current is null)
        {
            return null;
        }

        if (fromUser)
        {
            await _db.Drinks.Where(d => d.Id == id).ExecuteUpdateAsync(
                s => s.SetProperty(d => d.ImageId, imageId)
                    .SetProperty(d => d.ImageState, LabelImageState.Stored)
                    .SetProperty(d => d.ImageSourceUrl, (string?)null)
                    .SetProperty(d => d.ImageCredit, (string?)null)
                    .SetProperty(d => d.ImageLicense, (string?)null)
                    .SetProperty(d => d.ImagePage, (string?)null),
                ct);
        }
        else
        {
            await _db.Drinks.Where(d => d.Id == id).ExecuteUpdateAsync(
                s => s.SetProperty(d => d.ImageId, imageId).SetProperty(d => d.ImageState, LabelImageState.Stored),
                ct);
        }

        return new LabelImageChange(current.ImageState == LabelImageState.Stored ? current.ImageId : null);
    }

    public async Task RecordImageFailureAsync(Guid id, CancellationToken ct)
    {
        await _db.Drinks
            .Where(d => d.Id == id && d.ImageState == LabelImageState.Pending)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.ImageAttempts, d => d.ImageAttempts + 1), ct);
        await _db.Drinks
            .Where(d => d.Id == id && d.ImageState == LabelImageState.Pending && d.ImageAttempts >= Drink.MaxImageAttempts)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.ImageState, LabelImageState.Failed), ct);
    }

    public Task<int> CountFailedImagesAsync(CancellationToken ct)
    {
        return _db.Drinks.CountAsync(d => d.ImageState == LabelImageState.Failed, ct);
    }

    public Task<int> RequeueFailedImagesAsync(CancellationToken ct)
    {
        return _db.Drinks
            .Where(d => d.ImageState == LabelImageState.Failed && d.ImageSourceUrl != null)
            .ExecuteUpdateAsync(s => s.SetProperty(d => d.ImageState, LabelImageState.Pending).SetProperty(d => d.ImageAttempts, 0), ct);
    }

    public async Task<IReadOnlyList<Drink>> ListWithoutDedupKeyAsync(CancellationToken ct)
    {
        return await _db.Drinks.AsNoTracking().Where(d => d.DedupKey == string.Empty).ToListAsync(ct);
    }

    public Task SetDedupKeyAsync(Guid id, string dedupKey, CancellationToken ct)
    {
        return _db.Drinks.Where(d => d.Id == id).ExecuteUpdateAsync(s => s.SetProperty(d => d.DedupKey, dedupKey), ct);
    }

    public Task<ImportRun?> GetImportRunAsync(DrinkSource source, CancellationToken ct)
    {
        return _db.ImportRuns.AsNoTracking().FirstOrDefaultAsync(r => r.Source == source, ct);
    }

    public async Task SaveImportRunAsync(ImportRun run, CancellationToken ct)
    {
        var updated = await _db.ImportRuns.Where(r => r.Source == run.Source).ExecuteUpdateAsync(
            s => s.SetProperty(r => r.StartedAt, run.StartedAt)
                .SetProperty(r => r.FinishedAt, run.FinishedAt)
                .SetProperty(r => r.Seen, run.Seen)
                .SetProperty(r => r.Inserted, run.Inserted)
                .SetProperty(r => r.ErrorCode, run.ErrorCode),
            ct);
        if (updated == 0 && !await _db.TryInsertAsync(run, ct))
        {
            await SaveImportRunAsync(run, ct);
        }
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
        return Listed(category)
            .Where(d => EF.Functions.Like(d.SearchText, pattern) || EF.Functions.TrigramsAreWordSimilar(text, d.SearchText))
            .OrderByDescending(d => EF.Functions.Like(d.SearchText, pattern))
            .ThenByDescending(d => EF.Functions.TrigramsWordSimilarity(text, d.SearchText))
            .ThenBy(d => d.Name)
            .ThenBy(d => d.Id);
    }

    /// <summary>The query form of <see cref="Drink.IsListed"/>: keep the two in step.</summary>
    private IQueryable<Drink> Listed(DrinkCategory? category)
    {
        var query = _db.Drinks.AsNoTracking().Where(d =>
            d.Status == DrinkStatus.Approved
            || (d.Status == DrinkStatus.Pending
                && (d.Source == DrinkSource.OpenFoodFacts || d.Source == DrinkSource.Wikidata)
                && d.Producer != null
                && d.ImageState == LabelImageState.Stored));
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

    private static string? ExternalIdOf(Drink drink)
    {
        return drink.ExternalId;
    }

    private static string DedupKeyOf(Drink drink)
    {
        return drink.DedupKey;
    }

    private static string KeyTextOf(DrinkKey key)
    {
        return key.Text;
    }

    private static DrinkView ViewOf(Drink drink)
    {
        return drink.ToView();
    }
}
