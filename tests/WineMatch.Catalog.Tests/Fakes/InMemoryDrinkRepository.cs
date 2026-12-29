using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;

namespace WineMatch.Catalog.Tests.Fakes;

/// <summary>Same contract as the PostgreSQL repository, with a plain substring search instead of trigrams.</summary>
public sealed class InMemoryDrinkRepository : IDrinkRepository
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, Drink> _drinks = [];

    public Task<Drink> AddAsync(Drink drink, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_drinks.TryGetValue(drink.Id, out var existing))
            {
                return Task.FromResult(existing);
            }

            _drinks[drink.Id] = drink;
            return Task.FromResult(drink);
        }
    }

    public Task<Drink?> GetAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_drinks.GetValueOrDefault(id));
        }
    }

    public Task<IReadOnlyList<Drink>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<Drink> found = [.. ids.Where(_drinks.ContainsKey).Select(id => _drinks[id])];
            return Task.FromResult(found);
        }
    }

    public List<ImportRun> SavedRuns { get; } = [];

    public Task<DrinkPage> SearchListedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.IsListed && (category is null || d.Category == category) && d.SearchText.Contains(text, StringComparison.Ordinal), page);
    }

    public Task<DrinkPage> ListListedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.IsListed && (category is null || d.Category == category), page);
    }

    public Task<bool> SetUseCountAsync(Guid drinkId, bool posts, int count, DateTimeOffset at, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_drinks.TryGetValue(drinkId, out var drink) || (posts ? drink.PostCountAt >= at : drink.CardCountAt >= at))
            {
                return Task.FromResult(false);
            }

            _drinks[drinkId] = posts
                ? drink with { PostCount = count, PostCountAt = at, Popularity = drink.CardCount + count }
                : drink with { CardCount = count, CardCountAt = at, Popularity = drink.PostCount + count };
            return Task.FromResult(true);
        }
    }

    public Task<DrinkPage> ListByStatusAsync(DrinkStatus status, ReviewOrigin? origin, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.Status == status && (origin is null || (origin == ReviewOrigin.User) == (d.Source == DrinkSource.User)), page);
    }

    public Task<int> AddImportedAsync(IReadOnlyList<Drink> drinks, CancellationToken ct)
    {
        lock (_gate)
        {
            var inserted = 0;
            foreach (var drink in drinks)
            {
                if (_drinks.Values.Any(d => d.ExternalId == drink.ExternalId || (d.Category == drink.Category && d.DedupKey == drink.DedupKey)))
                {
                    continue;
                }

                _drinks[drink.Id] = drink;
                inserted++;
            }

            return Task.FromResult(inserted);
        }
    }

    public Task<IReadOnlyList<Drink>> ListPendingImagesAsync(int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<Drink> found = [.. _drinks.Values
                .Where(d => d.ImageState == LabelImageState.Pending && d.ImageSourceUrl is not null && d.Status != DrinkStatus.Rejected)
                .OrderBy(d => d.ImageAttempts).ThenBy(d => d.CreatedAt).Take(limit)];
            return Task.FromResult(found);
        }
    }

    public Task<LabelImageChange?> SetImageAsync(Guid id, Guid imageId, bool fromUser, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_drinks.TryGetValue(id, out var drink))
            {
                return Task.FromResult<LabelImageChange?>(null);
            }

            if (!fromUser && drink.ImageSourceUrl is null)
            {
                return Task.FromResult<LabelImageChange?>(null);
            }

            var previous = drink.ImageState == LabelImageState.Stored ? drink.ImageId : null;
            _drinks[id] = fromUser
                ? drink with { ImageId = imageId, ImageState = LabelImageState.Stored, ImageSourceUrl = null, ImageCredit = null, ImageLicense = null, ImagePage = null }
                : drink with { ImageId = imageId, ImageState = LabelImageState.Stored };
            return Task.FromResult<LabelImageChange?>(new LabelImageChange(previous));
        }
    }

    public Task<int> CountFailedImagesAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_drinks.Values.Count(d => d.ImageState == LabelImageState.Failed));
        }
    }

    public Task<int> RequeueFailedImagesAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            var failed = _drinks.Values.Where(d => d.ImageState == LabelImageState.Failed && d.ImageSourceUrl != null).ToList();
            foreach (var drink in failed)
            {
                _drinks[drink.Id] = drink with { ImageState = LabelImageState.Pending, ImageAttempts = 0 };
            }

            return Task.FromResult(failed.Count);
        }
    }

    public Task RecordImageFailureAsync(Guid id, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_drinks.TryGetValue(id, out var drink) && drink.ImageState == LabelImageState.Pending)
            {
                var attempts = drink.ImageAttempts + 1;
                _drinks[id] = drink with { ImageAttempts = attempts, ImageState = attempts >= Drink.MaxImageAttempts ? LabelImageState.Failed : LabelImageState.Pending };
            }

            return Task.CompletedTask;
        }
    }

    public Task<IReadOnlyList<Drink>> ListWithoutDedupKeyAsync(CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<Drink> found = [.. _drinks.Values.Where(d => d.DedupKey.Length == 0)];
            return Task.FromResult(found);
        }
    }

    public Task SetDedupKeyAsync(Guid id, string dedupKey, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_drinks.TryGetValue(id, out var drink))
            {
                _drinks[id] = drink with { DedupKey = dedupKey };
            }

            return Task.CompletedTask;
        }
    }

    public Task<ImportRun?> GetImportRunAsync(DrinkSource source, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(SavedRuns.LastOrDefault(r => r.Source == source));
        }
    }

    public Task SaveImportRunAsync(ImportRun run, CancellationToken ct)
    {
        lock (_gate)
        {
            SavedRuns.Add(run with { StoppedAt = SavedRuns.LastOrDefault(r => r.Source == run.Source)?.StoppedAt ?? run.StoppedAt });
            return Task.CompletedTask;
        }
    }

    public Task<DrinkPage> ListProposedByAsync(string userId, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.ProposedBy == userId, page);
    }

    public Task<bool> TryReviewAsync(Guid id, DrinkStatus status, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_drinks.TryGetValue(id, out var drink) || drink.Status != DrinkStatus.Pending)
            {
                return Task.FromResult(false);
            }

            _drinks[id] = drink with { Status = status, ReviewedAt = now };
            return Task.FromResult(true);
        }
    }

    public Task<bool> TryCorrectAsync(Drink corrected, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_drinks.TryGetValue(corrected.Id, out var drink) || drink.Status != DrinkStatus.Pending || (drink.Popularity > 0 && drink.Category != corrected.Category))
            {
                return Task.FromResult(false);
            }

            _drinks[drink.Id] = corrected;
            return Task.FromResult(true);
        }
    }

    public async Task StopSourceAsync(DrinkSource source, DateTimeOffset now, CancellationToken ct)
    {
        await SaveImportRunAsync(ImportRun.Started(source, now) with { StoppedAt = now }, ct);
        lock (_gate)
        {
            foreach (var drink in _drinks.Values.Where(d => d.Source == source && d.ImageState is (LabelImageState.Pending or LabelImageState.Failed)).ToList())
            {
                _drinks[drink.Id] = drink with { ImageState = LabelImageState.None, ImageSourceUrl = null };
            }
        }
    }

    public Task<IReadOnlyList<SourceImage>> ListSourceImagesAsync(DrinkSource source, int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyList<SourceImage> found = [.. _drinks.Values
                .Where(d => d.Source == source && d.ImageState == LabelImageState.Stored && (d.ImageSourceUrl is not null || d.Popularity == 0))
                .Take(limit).Select(d => new SourceImage(d.Id, d.ImageId!.Value))];
            return Task.FromResult(found);
        }
    }

    public Task ClearSourceImagesAsync(DrinkSource source, IReadOnlyList<Guid> imageIds, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var drink in _drinks.Values.Where(d => d.Source == source && d.ImageId is { } id && imageIds.Contains(id)).ToList())
            {
                _drinks[drink.Id] = drink with { ImageId = null, ImageState = LabelImageState.None, ImageSourceUrl = null, ImageCredit = null, ImageLicense = null, ImagePage = null };
            }

            return Task.CompletedTask;
        }
    }

    public Task<SourceRemoval> DeleteUnusedAsync(DrinkSource source, CancellationToken ct)
    {
        lock (_gate)
        {
            var unused = _drinks.Values.Where(d => d.Source == source && d.Popularity == 0 && d.ImageState != LabelImageState.Stored).ToList();
            unused.ForEach(d => _drinks.Remove(d.Id));
            return Task.FromResult(new SourceRemoval(unused.Count, _drinks.Values.Count(d => d.Source == source && d.Popularity > 0)));
        }
    }

    public Task<int> AddMissingAsync(IReadOnlyList<Drink> drinks, CancellationToken ct)
    {
        lock (_gate)
        {
            var inserted = 0;
            foreach (var drink in drinks)
            {
                if (_drinks.Values.Any(d => d.ExternalId is not null && d.Category == drink.Category && d.DedupKey == drink.DedupKey))
                {
                    continue;
                }

                if (_drinks.TryAdd(drink.Id, drink))
                {
                    inserted++;
                }
            }

            return Task.FromResult(inserted);
        }
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var deleted = 0;
            var anonymized = 0;
            foreach (var drink in _drinks.Values.Where(d => d.ProposedBy == userId).ToList())
            {
                if (drink.Status == DrinkStatus.Approved)
                {
                    _drinks[drink.Id] = drink with { ProposedBy = null };
                    anonymized++;
                }
                else
                {
                    _drinks.Remove(drink.Id);
                    deleted++;
                }
            }

            return Task.FromResult(new UserDataDeletion(deleted, anonymized));
        }
    }

    private Task<DrinkPage> Page(Func<Drink, bool> filter, PageRequest page)
    {
        lock (_gate)
        {
            var all = _drinks.Values.Where(filter).OrderBy(d => d.Name, StringComparer.Ordinal).ToList();
            var items = all.Skip(page.Skip).Take(page.PageSize).Select(d => d.ToView()).ToList();
            return Task.FromResult(DrinkPage.Create(items, page, all.Count));
        }
    }
}
