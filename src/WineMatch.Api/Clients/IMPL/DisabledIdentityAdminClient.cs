using WineMatch.Api.Clients.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Clients.IMPL;

/// <summary>Without the admin API (<c>IdentityAdmin:Enabled = false</c>) the flows that need it stop before starting.</summary>
public sealed class DisabledIdentityAdminClient : IIdentityAdminClient
{
    public Task EnsureAvailableAsync(CancellationToken ct)
    {
        throw Unavailable();
    }

    public Task DeleteUserAsync(string userId, CancellationToken ct)
    {
        throw Unavailable();
    }

    public Task AddRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        throw Unavailable();
    }

    public Task RemoveRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        throw Unavailable();
    }

    private static WineMatchException Unavailable()
    {
        return new WineMatchException(ErrorCodes.IdentityUnavailable, "The identity admin API is disabled.", StatusCodes.Status503ServiceUnavailable);
    }
}
