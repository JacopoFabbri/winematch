using WineMatch.Api.Clients.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Tests.Fakes;

public sealed class FakeIdentityAdminClient : IIdentityAdminClient
{
    public bool Available { get; set; } = true;

    public List<string> DeletedUsers { get; } = [];

    public List<string> GrantedRoles { get; } = [];

    public Task EnsureAvailableAsync(CancellationToken ct)
    {
        Check();
        return Task.CompletedTask;
    }

    public Task DeleteUserAsync(string userId, CancellationToken ct)
    {
        Check();
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }

    public Task AddRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        Check();
        GrantedRoles.Add(userId + ":" + role);
        return Task.CompletedTask;
    }

    public List<string> RemovedRoles { get; } = [];

    public Task RemoveRealmRoleAsync(string userId, string role, CancellationToken ct)
    {
        Check();
        RemovedRoles.Add(userId + ":" + role);
        return Task.CompletedTask;
    }

    private void Check()
    {
        if (!Available)
        {
            throw new WineMatchException(ErrorCodes.IdentityUnavailable, "fake", 503);
        }
    }
}
