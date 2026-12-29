using WineMatch.Profiles.Models;

namespace WineMatch.Profiles.Services.INT;

/// <summary>Accounts closed by an admin (see <see cref="Suspension"/>).</summary>
public interface ISuspensionService
{
    Task SuspendAsync(string userId, SuspendRequest request, CancellationToken ct);

    Task ReactivateAsync(string userId, CancellationToken ct);

    Task<SuspendedUsers> LookupAsync(SuspensionLookupRequest request, CancellationToken ct);
}
