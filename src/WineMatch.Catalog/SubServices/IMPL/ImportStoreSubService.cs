using WineMatch.Catalog.Models;
using WineMatch.Catalog.Repositories.INT;
using WineMatch.Catalog.SubServices.INT;

namespace WineMatch.Catalog.SubServices.IMPL;

public sealed class ImportStoreSubService : IImportStoreSubService
{
    /// <summary>Drinks checked and written per round: the lookup of the known keys stays one small query.</summary>
    private const int BatchSize = 500;

    private readonly IDrinkRepository _drinks;

    public ImportStoreSubService(IDrinkRepository drinks)
    {
        _drinks = drinks;
    }

    public async Task<int> SaveAsync(IReadOnlyList<ImportCandidate> candidates, DateTimeOffset now, CancellationToken ct)
    {
        var inserted = 0;
        foreach (var batch in candidates.Chunk(BatchSize))
        {
            // The source may be stopped while its candidates are being read or stored.
            var run = await _drinks.GetImportRunAsync(batch[0].Source, ct);
            if (run?.StoppedAt is not null)
            {
                break;
            }

            var drinks = new List<Drink>(batch.Length);
            foreach (var candidate in batch)
            {
                drinks.Add(Drink.Imported(Guid.CreateVersion7(now), candidate, now));
            }

            inserted += await _drinks.AddImportedAsync(drinks, ct);
        }

        return inserted;
    }
}
