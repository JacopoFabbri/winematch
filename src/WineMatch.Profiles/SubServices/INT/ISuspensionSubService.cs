using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.SubServices.INT;

public interface ISuspensionSubService
{
    /// <summary>Idempotent. VALIDATION_FAILED (400) without the admin; SUSPEND_SELF (400) when the admin is the user.</summary>
    Task SuspendAsync(string userId, SuspendRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Idempotent.</summary>
    Task ReactivateAsync(string userId, CancellationToken ct);

    Task<SuspendedUsers> LookupAsync(IReadOnlyList<string>? userIds, CancellationToken ct);
}
