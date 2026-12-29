using Microsoft.AspNetCore.Http;
using WineMatch.Discovery.Models;
using WineMatch.Discovery.Services.INT;
using WineMatch.Discovery.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Discovery.Services.IMPL;

public sealed class PoolService : IPoolService
{
    internal const int DefaultLimit = 10;
    internal const int MaxLimit = 30;

    private readonly ICandidateStoreSubService _store;
    private readonly ICandidateSyncService _sync;
    private readonly IPoolSettingsSubService _settings;
    private readonly IPoolQuerySubService _query;
    private readonly IPoolRankingSubService _ranking;
    private readonly IUserDataSubService _userData;
    private readonly TimeProvider _time;

    public PoolService(
        ICandidateStoreSubService store,
        ICandidateSyncService sync,
        IPoolSettingsSubService settings,
        IPoolQuerySubService query,
        IPoolRankingSubService ranking,
        IUserDataSubService userData,
        TimeProvider time)
    {
        _store = store;
        _sync = sync;
        _settings = settings;
        _query = query;
        _ranking = ranking;
        _userData = userData;
        _time = time;
    }

    public async Task<PoolPage> GetPoolAsync(string userId, int? limit, CancellationToken ct)
    {
        var today = Today();
        var viewer = await RequireViewerAsync(userId, ct);
        var settings = await _settings.GetEffectiveAsync(viewer, today, ct);
        var candidates = await _query.FindAsync(settings, today, ct);
        var size = Math.Clamp(limit ?? DefaultLimit, 1, MaxLimit);
        var picks = _ranking.Rank(viewer.Vector, candidates, settings.SimilarPercent, size, _ranking.SeedFor(userId, today));
        return new PoolPage(picks);
    }

    public async Task<IReadOnlyList<UserAffinity>> GetAffinitiesAsync(string userId, AffinityRequest request, CancellationToken ct)
    {
        var viewer = await RequireViewerAsync(userId, ct);
        var candidates = await _store.ListAsync(request.UserIds ?? [], ct);
        return _ranking.Affinities(viewer.Vector, candidates);
    }

    public Task MarkSeenAsync(string userId, MarkSeenRequest request, CancellationToken ct)
    {
        return _query.MarkSeenAsync(userId, request, _time.GetUtcNow(), ct);
    }

    public async Task<PoolSettingsView> GetSettingsAsync(string userId, CancellationToken ct)
    {
        var viewer = await RequireViewerAsync(userId, ct);
        var settings = await _settings.GetEffectiveAsync(viewer, Today(), ct);
        return settings.ToView();
    }

    public async Task<PoolSettingsView> SaveSettingsAsync(string userId, SavePoolSettingsRequest request, CancellationToken ct)
    {
        await RequireViewerAsync(userId, ct);
        var settings = await _settings.SaveAsync(userId, request, _time.GetUtcNow(), ct);
        return settings.ToView();
    }

    public Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return _userData.DeleteAsync(userId, ct);
    }

    /// <summary>A profile just created may not have reached Discovery yet: read it now instead of failing.</summary>
    private async Task<Candidate> RequireViewerAsync(string userId, CancellationToken ct)
    {
        var viewer = await _store.GetAsync(userId, ct) ?? await _sync.SyncUserAsync(userId, ct);
        return viewer ?? throw new WineMatchException(ErrorCodes.ProfileNotFound, $"User {userId} has no profile.", StatusCodes.Status404NotFound);
    }

    private DateOnly Today()
    {
        return DateOnly.FromDateTime(_time.GetUtcNow().UtcDateTime);
    }
}
