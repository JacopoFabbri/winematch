using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.SubServices.IMPL;

public sealed class ProfileSourceSubService : IProfileSourceSubService
{
    internal const int ChangesPageSize = 100;

    private readonly IProfilesClient _profiles;
    private readonly ICatalogClient _catalog;

    public ProfileSourceSubService(IProfilesClient profiles, ICatalogClient catalog)
    {
        _profiles = profiles;
        _catalog = catalog;
    }

    public async Task<ProfileSnapshot?> GetSnapshotAsync(string userId, CancellationToken ct)
    {
        try
        {
            return await _profiles.GetSnapshotAsync(userId, ct);
        }
        catch (WineMatchException ex) when (ex.Code == ErrorCodes.ProfileNotFound)
        {
            return null;
        }
    }

    public Task<ProfileSnapshotPage> ListChangesAsync(SyncCursor after, CancellationToken ct)
    {
        return _profiles.ListChangesAsync(after, ChangesPageSize, ct);
    }

    public async Task<IReadOnlyDictionary<Guid, DrinkAttributes>> GetDrinksAsync(IReadOnlyList<SnapshotEntry> entries, CancellationToken ct)
    {
        var ids = entries.Select(DrinkIdOf).Distinct().ToList();
        var drinks = new Dictionary<Guid, DrinkAttributes>();
        foreach (var chunk in ids.Chunk(DrinkBatchRequest.MaxIds))
        {
            foreach (var drink in await _catalog.GetManyAsync(chunk, ct))
            {
                drinks[drink.Id] = drink;
            }
        }

        return drinks;
    }

    private static Guid DrinkIdOf(SnapshotEntry entry)
    {
        return entry.DrinkId;
    }
}
