using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Repositories.INT;

public interface ISuspensionRepository
{
    /// <summary>False when the user is already suspended: the first decision stays.</summary>
    Task<bool> TryAddAsync(Suspension suspension, CancellationToken ct);

    Task<IReadOnlyList<string>> ListSuspendedAsync(IReadOnlyList<string> userIds, CancellationToken ct);

    /// <summary>Ends the suspension (also with the user's data); 0 when there was none.</summary>
    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
