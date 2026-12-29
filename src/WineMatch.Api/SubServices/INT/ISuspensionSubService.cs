namespace WineMatch.Api.SubServices.INT;

/// <summary>Suspended accounts, kept by Profiles and refused here.</summary>
public interface ISuspensionSubService
{
    /// <summary>
    /// For every request: cached briefly, so another gateway instance follows within <c>CacheDuration</c>. When
    /// Profiles does not answer the account counts as active: an outage must not lock everyone out.
    /// </summary>
    Task<bool> IsSuspendedAsync(string userId, CancellationToken ct);

    /// <summary>Asks Profiles, no cache: throws ACCOUNT_SUSPENDED (403), and SERVICE_UNAVAILABLE when it does not answer.</summary>
    Task EnsureActiveAsync(string userId, CancellationToken ct);

    /// <summary>The suspended ones among <paramref name="userIds"/>.</summary>
    Task<IReadOnlySet<string>> LookupAsync(IReadOnlyList<string> userIds, CancellationToken ct);

    /// <summary>Throws SUSPEND_SELF (400).</summary>
    Task SuspendAsync(string adminId, string userId, CancellationToken ct);

    Task ReactivateAsync(string userId, CancellationToken ct);
}
