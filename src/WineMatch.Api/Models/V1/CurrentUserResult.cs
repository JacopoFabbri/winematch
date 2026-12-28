namespace WineMatch.Api.Models.V1;

/// <summary>
/// Session of the caller. Anonymous callers get <c>Authenticated = false</c> instead of a 401.
/// <c>HasAccess</c> is false for an account without a WineMatch role (the age check is not done yet).
/// </summary>
public sealed record CurrentUserResult(
    bool Authenticated,
    bool HasAccess,
    string? UserId,
    string? Username,
    string? DisplayName,
    string? Email,
    IReadOnlyList<string> Roles)
{
    public static readonly CurrentUserResult Anonymous = new(false, false, null, null, null, null, []);
}
