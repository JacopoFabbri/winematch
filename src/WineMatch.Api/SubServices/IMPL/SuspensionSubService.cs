using Microsoft.Extensions.Caching.Memory;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Moderation;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.SubServices.IMPL;

public sealed partial class SuspensionSubService : ISuspensionSubService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromSeconds(30);

    /// <summary>Every request waits for this check: it must not wait for the retries of a service that is down.</summary>
    private static readonly TimeSpan CheckTimeout = TimeSpan.FromSeconds(2);

    private readonly IProfilesClient _profiles;
    private readonly IMemoryCache _cache;
    private readonly ILogger<SuspensionSubService> _logger;

    public SuspensionSubService(IProfilesClient profiles, IMemoryCache cache, ILogger<SuspensionSubService> logger)
    {
        _profiles = profiles;
        _cache = cache;
        _logger = logger;
    }

    public async Task<bool> IsSuspendedAsync(string userId, CancellationToken ct)
    {
        var key = new SuspensionCacheKey(userId);
        if (_cache.TryGetValue(key, out bool cached))
        {
            return cached;
        }

        var suspended = await CheckAsync(userId, ct);
        _cache.Set(key, suspended, CacheDuration);
        return suspended;
    }

    public async Task EnsureActiveAsync(string userId, CancellationToken ct)
    {
        if ((await LookupAsync([userId], ct)).Contains(userId))
        {
            throw new WineMatchException(ErrorCodes.AccountSuspended, $"Account {userId} is suspended.", StatusCodes.Status403Forbidden);
        }
    }

    public async Task<IReadOnlySet<string>> LookupAsync(IReadOnlyList<string> userIds, CancellationToken ct)
    {
        var suspended = await _profiles.LookupSuspendedAsync(new SuspensionLookupDto(userIds), ct);
        return new HashSet<string>(suspended.UserIds, StringComparer.Ordinal);
    }

    public async Task SuspendAsync(string adminId, string userId, CancellationToken ct)
    {
        await _profiles.SuspendAsync(userId, new SuspendDto(adminId), ct);
        _cache.Remove(new SuspensionCacheKey(userId));
    }

    public async Task ReactivateAsync(string userId, CancellationToken ct)
    {
        await _profiles.ReactivateAsync(userId, ct);
        _cache.Remove(new SuspensionCacheKey(userId));
    }

    private async Task<bool> CheckAsync(string userId, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(CheckTimeout);
        try
        {
            return (await LookupAsync([userId], timeout.Token)).Contains(userId);
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            LogCheckFailed(ex, userId);
            return false;
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Suspension of {UserId} not checked: the account counts as active")]
    private partial void LogCheckFailed(Exception exception, string userId);
}
