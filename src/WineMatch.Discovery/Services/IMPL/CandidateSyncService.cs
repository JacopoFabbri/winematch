using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.IMPL;
using WineMatch.Discovery.SubServices.INT;

namespace WineMatch.Discovery.Services.IMPL;

public sealed class CandidateSyncService : ICandidateSyncService
{
    private readonly IProfileSourceSubService _source;
    private readonly ITasteVectorSubService _vectors;
    private readonly ICandidateStoreSubService _store;

    public CandidateSyncService(IProfileSourceSubService source, ITasteVectorSubService vectors, ICandidateStoreSubService store)
    {
        _source = source;
        _vectors = vectors;
        _store = store;
    }

    public async Task<Candidate?> SyncUserAsync(string userId, CancellationToken ct)
    {
        var snapshot = await _source.GetSnapshotAsync(userId, ct);
        if (snapshot is null)
        {
            await _store.DeleteAsync(userId, ct);
            return null;
        }

        return await SaveAsync(snapshot, ct);
    }

    public async Task<int> SyncChangesAsync(CancellationToken ct)
    {
        var cursor = await _store.GetCursorAsync(ct);
        var read = 0;
        while (true)
        {
            var page = await _source.ListChangesAsync(cursor, ct);
            foreach (var snapshot in page.Items)
            {
                await SaveAsync(snapshot, ct);
                cursor = cursor.After(snapshot);
                read++;
            }

            await _store.SaveCursorAsync(cursor, ct);
            if (page.Items.Count < ProfileSourceSubService.ChangesPageSize)
            {
                return read;
            }
        }
    }

    private async Task<Candidate> SaveAsync(ProfileSnapshot snapshot, CancellationToken ct)
    {
        var drinks = await _source.GetDrinksAsync(snapshot.Entries, ct);
        var vector = _vectors.Build(snapshot.Entries, drinks);
        return await _store.SaveAsync(snapshot, vector, ct);
    }
}
