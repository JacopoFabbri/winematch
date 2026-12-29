namespace WineMatch.Api.Clients.INT;

/// <summary>The accounts of the identity provider. Every method throws IDENTITY_UNAVAILABLE (503) when it cannot reach it.</summary>
public interface IIdentityAdminClient
{
    /// <summary>Checks that the admin API answers: called before a flow that cannot stop half-way.</summary>
    Task EnsureAvailableAsync(CancellationToken ct);

    /// <summary>Idempotent: a missing user counts as deleted.</summary>
    Task DeleteUserAsync(string userId, CancellationToken ct);

    /// <summary>Idempotent.</summary>
    Task AddRealmRoleAsync(string userId, string role, CancellationToken ct);

    /// <summary>Idempotent: a missing user, or one without the role, counts as done.</summary>
    Task RemoveRealmRoleAsync(string userId, string role, CancellationToken ct);
}
