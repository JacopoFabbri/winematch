using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Stores the imported drinks, pending, skipping those the catalog already has.</summary>
public interface IImportStoreSubService
{
    /// <summary>Returns how many drinks were inserted.</summary>
    Task<int> SaveAsync(IReadOnlyList<ImportCandidate> candidates, DateTimeOffset now, CancellationToken ct);
}
