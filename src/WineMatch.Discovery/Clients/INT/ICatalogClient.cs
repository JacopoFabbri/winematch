using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Clients.INT;

public interface ICatalogClient
{
    /// <summary>At most <see cref="DrinkBatchRequest.MaxIds"/> ids; unknown ids are left out of the answer.</summary>
    Task<IReadOnlyList<DrinkAttributes>> GetManyAsync(IReadOnlyList<Guid> ids, CancellationToken ct);
}
