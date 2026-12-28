using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface ICandidateStoreSubService
{
    Task<Candidate?> GetAsync(string userId, CancellationToken ct);

    /// <summary>Saves the candidate built from the snapshot (an older snapshot does not overwrite a newer row).</summary>
    Task<Candidate> SaveAsync(ProfileSnapshot snapshot, TasteVector vector, CancellationToken ct);

    Task DeleteAsync(string userId, CancellationToken ct);

    Task<SyncCursor> GetCursorAsync(CancellationToken ct);

    Task SaveCursorAsync(SyncCursor cursor, CancellationToken ct);
}
