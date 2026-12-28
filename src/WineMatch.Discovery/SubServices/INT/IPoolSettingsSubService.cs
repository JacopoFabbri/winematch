using WineMatch.Discovery.Models;

namespace WineMatch.Discovery.SubServices.INT;

public interface IPoolSettingsSubService
{
    /// <summary>The saved filters, or the defaults from the viewer's profile.</summary>
    Task<PoolSettings> GetEffectiveAsync(Candidate viewer, DateOnly today, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with the <c>problems</c>.</summary>
    Task<PoolSettings> SaveAsync(string userId, SavePoolSettingsRequest request, DateTimeOffset now, CancellationToken ct);
}
