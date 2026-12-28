using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface IUserDataSubService
{
    /// <summary>Idempotent: candidate, settings, seen cards (both ways) and likes (both ways).</summary>
    Task<UserDataDeletion> DeleteAsync(string userId, CancellationToken ct);
}
