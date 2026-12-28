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

    public Task<DrinkPage> SearchApprovedAsync(string text, DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.Status == DrinkStatus.Approved && (category is null || d.Category == category) && d.SearchText.Contains(text, StringComparison.Ordinal), page);
    }

    public Task<DrinkPage> ListApprovedAsync(DrinkCategory? category, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.Status == DrinkStatus.Approved && (category is null || d.Category == category), page);
    }

    public Task<DrinkPage> ListByStatusAsync(DrinkStatus status, PageRequest page, CancellationToken ct)
    {
        return Page(d => d.Status == status, page);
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

    public Task<int> AddMissingAsync(IReadOnlyList<Drink> drinks, CancellationToken ct)
    {
        lock (_gate)
        {
            var inserted = 0;
            foreach (var drink in drinks)
            {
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
