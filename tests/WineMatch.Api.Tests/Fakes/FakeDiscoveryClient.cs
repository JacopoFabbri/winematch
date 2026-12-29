using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Discovery;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Discovery in memory: the pool returns what a test put in it; likes are a set of (from, to).</summary>
public sealed class FakeDiscoveryClient : IDiscoveryClient
{
    private readonly Lock _gate = new();
    private readonly Dictionary<string, List<PoolPickDto>> _pools = new(StringComparer.Ordinal);
    private readonly List<(string From, string To, DateTimeOffset At)> _likes = [];
    private readonly List<(string Viewer, string Seen)> _seen = [];

    public void SetPool(string userId, params PoolPickDto[] picks)
    {
        lock (_gate)
        {
            _pools[userId] = [.. picks];
        }
    }

    public bool WasSeen(string viewer, string seen)
    {
        lock (_gate)
        {
            return _seen.Contains((viewer, seen));
        }
    }

    public Task<PoolPageDto> GetPoolAsync(string userId, int? limit, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_pools.TryGetValue(userId, out var picks))
            {
                throw new WineMatchException(ErrorCodes.ProfileNotFound, "missing", StatusCodes.Status404NotFound);
            }

            return Task.FromResult(new PoolPageDto([.. picks]));
        }
    }

    /// <summary>Every organizer has the same affinity: the order of the events is the one of Events.</summary>
    public Task<IReadOnlyList<UserAffinityDto>> GetAffinitiesAsync(string userId, AffinityRequestDto request, CancellationToken ct)
    {
        var affinities = new List<UserAffinityDto>();
        foreach (var id in request.UserIds)
        {
            affinities.Add(new UserAffinityDto(id, 50));
        }

        return Task.FromResult<IReadOnlyList<UserAffinityDto>>(affinities);
    }

    public Task MarkSeenAsync(string userId, MarkSeenDto request, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var seen in request.UserIds)
            {
                _seen.Add((userId, seen));
            }
        }

        return Task.CompletedTask;
    }

    public Task<PoolSettingsDto> GetSettingsAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(new PoolSettingsDto("IT", null, null, 20, 40, [], 70, true));
    }

    public Task<PoolSettingsDto> SaveSettingsAsync(string userId, SavePoolSettingsDto request, CancellationToken ct)
    {
        return Task.FromResult(new PoolSettingsDto(
            request.CountryCode, request.CityOsmId, request.CityName, request.MinAge, request.MaxAge, request.Genders ?? [], request.SimilarPercent, false));
    }

    public Task LikeAsync(string userId, string targetId, CancellationToken ct)
    {
        if (userId == targetId)
        {
            throw new WineMatchException(ErrorCodes.CannotLikeSelf, "self");
        }

        lock (_gate)
        {
            _likes.Add((userId, targetId, DateTimeOffset.UtcNow));
        }

        return Task.CompletedTask;
    }

    public Task UnlikeAsync(string userId, string targetId, CancellationToken ct)
    {
        lock (_gate)
        {
            _likes.RemoveAll(l => l.From == userId && l.To == targetId);
        }

        return Task.CompletedTask;
    }

    public Task<LikeStateDto> GetLikeStateAsync(string userId, string targetId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(new LikeStateDto(_likes.Exists(l => l.From == userId && l.To == targetId)));
        }
    }

    public Task<ReceivedLikePageDto> ListReceivedLikesAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            var items = _likes.Where(l => l.To == userId).OrderByDescending(l => l.At).Select(l => new ReceivedLikeDto(l.From, l.At)).ToList();
            return Task.FromResult(new ReceivedLikePageDto(items, 1, 20, items.Count));
        }
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }
}
