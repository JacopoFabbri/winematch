using System.Globalization;
using WineMatch.Discovery.Clients.INT;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Discovery.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<ProfileSnapshot> GetSnapshotAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ProfileSnapshot>("internal/profiles/" + Uri.EscapeDataString(userId) + "/discovery", ct);
    }

    public Task<ProfileSnapshotPage> ListChangesAsync(SyncCursor after, int limit, CancellationToken ct)
    {
        var changedAt = Uri.EscapeDataString(after.ChangedAt.ToString("O", CultureInfo.InvariantCulture));
        var path = string.Create(
            CultureInfo.InvariantCulture,
            $"internal/profiles/discovery/changes?afterChangedAt={changedAt}&afterUserId={Uri.EscapeDataString(after.UserId)}&limit={limit}");
        return GetAsync<ProfileSnapshotPage>(path, ct);
    }
}
