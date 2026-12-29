namespace WineMatch.Api.Services.INT;

public interface IAccountService
{
    /// <summary>
    /// Deletes every datum of the user in every service, the files (photos of profile, posts and events; the chat
    /// files go with the chats) and finally the account of the identity provider. Idempotent: after an error it can be
    /// repeated. Throws IDENTITY_UNAVAILABLE (503) before deleting anything when the identity provider is unreachable.
    /// </summary>
    Task DeleteAsync(string userId, CancellationToken ct);
}
