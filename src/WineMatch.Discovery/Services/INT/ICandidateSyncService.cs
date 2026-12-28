using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.Services.INT;

/// <summary>Keeps the candidates in step with Profiles.</summary>
public interface ICandidateSyncService
{
    /// <summary>Reads the user again from Profiles: saves the candidate, or deletes it when the profile is gone.</summary>
    Task<Candidate?> SyncUserAsync(string userId, CancellationToken ct);

    /// <summary>Reads every profile changed since the cursor, page by page. Returns how many were read.</summary>
    Task<int> SyncChangesAsync(CancellationToken ct);
}
