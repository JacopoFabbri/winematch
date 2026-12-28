using WineMatch.Chat.Clients.INT;
using WineMatch.Chat.Models;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Chat.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<ProfileRef> GetAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ProfileRef>("internal/profiles/" + Uri.EscapeDataString(userId), ct);
    }
}
