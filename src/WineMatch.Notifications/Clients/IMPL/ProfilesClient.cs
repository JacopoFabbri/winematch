using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Notifications.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<ProfileName> GetAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ProfileName>("internal/profiles/" + Uri.EscapeDataString(userId), ct);
    }
}
