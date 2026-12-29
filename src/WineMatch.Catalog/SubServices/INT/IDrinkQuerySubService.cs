using WineMatch.ServiceDefaults.Models;
using WineMatch.Catalog.Models;

namespace WineMatch.Catalog.SubServices.INT;

/// <summary>Reads of the catalog.</summary>
public interface IDrinkQuerySubService
{
    /// <summary>Listed drinks only (approved, or imported and complete); an empty text lists them by name.</summary>
    Task<DrinkPage> SearchAsync(string? text, DrinkCategory? category, PageRequest page, CancellationToken ct);

    /// <summary>Throws <c>DRINK_NOT_FOUND</c> (404).</summary>
    Task<DrinkView> GetAsync(Guid id, CancellationToken ct);

    /// <summary>
    /// Drinks of any status, in no particular order; unknown ids are left out. Throws <c>VALIDATION_FAILED</c> above
    /// <see cref="DrinkBatchRequest.MaxIds"/> ids.
    /// </summary>
    Task<IReadOnlyList<DrinkView>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);
}
