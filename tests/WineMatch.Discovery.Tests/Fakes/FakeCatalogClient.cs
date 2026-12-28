using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Tests.Fakes;

/// <summary>Like the Catalog batch: unknown ids are left out; more than the batch limit fails.</summary>
public sealed class FakeCatalogClient : ICatalogClient
{
    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, DrinkAttributes> _drinks = [];

    public void Add(DrinkAttributes drink)
    {
        lock (_gate)
        {
            _drinks[drink.Id] = drink;
        }
    }

    public Task<IReadOnlyList<DrinkAttributes>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct)
    {
        if (ids.Count > DrinkBatchRequest.MaxIds)
        {
            throw new InvalidOperationException("Batch over the Catalog limit.");
        }

        lock (_gate)
        {
            List<DrinkAttributes> found = [];
            foreach (var id in ids)
            {
                if (_drinks.TryGetValue(id, out var drink))
                {
                    found.Add(drink);
                }
            }

            return Task.FromResult<IReadOnlyList<DrinkAttributes>>(found);
        }
    }
}
