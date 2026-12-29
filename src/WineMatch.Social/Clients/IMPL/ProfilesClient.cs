using WineMatch.ServiceDefaults.Clients;
using WineMatch.Social.Clients.INT;
using WineMatch.Social.Models;

namespace WineMatch.Social.Clients.IMPL;

public sealed class ProfilesClient : DownstreamClient, IProfilesClient
{
    private const string Users = "internal/follows/users/";

    public ProfilesClient(HttpClient http) : base(http)
    {
    }

    public Task<RelationRef> GetRelationAsync(string viewerId, string ownerId, CancellationToken ct)
    {
        return GetAsync<RelationRef>($"internal/follows/relation?viewerId={Uri.EscapeDataString(viewerId)}&ownerId={Uri.EscapeDataString(ownerId)}", ct);
    }

    public Task<UserIdList> ListFollowingIdsAsync(string userId, CancellationToken ct)
    {
        return GetAsync<UserIdList>(Users + Uri.EscapeDataString(userId) + "/following-ids", ct);
    }

    public async Task<IReadOnlyList<UserRef>> ListMutualsAsync(string userId, CancellationToken ct)
    {
        return await GetAsync<List<UserRef>>(Users + Uri.EscapeDataString(userId) + "/mutuals", ct);
    }

    public Task<BlockedRef> GetBlockedAsync(string userId, CancellationToken ct)
    {
        return GetAsync<BlockedRef>("internal/blocks/users/" + Uri.EscapeDataString(userId) + "/ids", ct);
    }
}
