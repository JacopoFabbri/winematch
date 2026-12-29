using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Discovery;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Api.Clients.IMPL;

public sealed class DiscoveryClient : DownstreamClient, IDiscoveryClient
{
    private const string Base = "internal/discovery/users/";
    private const int DefaultPageSize = 20;

    public DiscoveryClient(HttpClient http) : base(http)
    {
    }

    public Task<PoolPageDto> GetPoolAsync(string userId, int? limit, CancellationToken ct)
    {
        var query = limit is { } l ? "?limit=" + l.ToString(CultureInfo.InvariantCulture) : string.Empty;
        return GetAsync<PoolPageDto>(User(userId) + "/pool" + query, ct);
    }

    public async Task<IReadOnlyList<UserAffinityDto>> GetAffinitiesAsync(string userId, AffinityRequestDto request, CancellationToken ct)
    {
        return await PostAsync<AffinityRequestDto, List<UserAffinityDto>>(User(userId) + "/affinities", request, ct);
    }

    public Task MarkSeenAsync(string userId, MarkSeenDto request, CancellationToken ct)
    {
        return PostAsync(User(userId) + "/seen", request, ct);
    }

    public Task<PoolSettingsDto> GetSettingsAsync(string userId, CancellationToken ct)
    {
        return GetAsync<PoolSettingsDto>(User(userId) + "/settings", ct);
    }

    public Task<PoolSettingsDto> SaveSettingsAsync(string userId, SavePoolSettingsDto request, CancellationToken ct)
    {
        return PutAsync<SavePoolSettingsDto, PoolSettingsDto>(User(userId) + "/settings", request, ct);
    }

    public Task LikeAsync(string userId, string targetId, CancellationToken ct)
    {
        return PutAsync<object?>(Like(userId, targetId), null, ct);
    }

    public Task UnlikeAsync(string userId, string targetId, CancellationToken ct)
    {
        return DeleteAsync(Like(userId, targetId), ct);
    }

    public Task<LikeStateDto> GetLikeStateAsync(string userId, string targetId, CancellationToken ct)
    {
        return GetAsync<LikeStateDto>(Like(userId, targetId), ct);
    }

    public Task<ReceivedLikePageDto> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"?page={page ?? 1}&pageSize={pageSize ?? DefaultPageSize}");
        return GetAsync<ReceivedLikePageDto>(User(userId) + "/likes/received" + query, ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/discovery/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(User(userId) + "/data", ct);
    }

    private static string User(string userId)
    {
        return Base + Uri.EscapeDataString(userId);
    }

    private static string Like(string userId, string targetId)
    {
        return User(userId) + "/likes/" + Uri.EscapeDataString(targetId);
    }
}
