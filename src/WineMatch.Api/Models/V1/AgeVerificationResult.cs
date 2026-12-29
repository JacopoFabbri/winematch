namespace WineMatch.Api.Models.V1;

/// <summary>
/// Where the browser goes next: the login again, so the session cookie carries the new role (Keycloak still has its
/// session: no password asked), or the home when the account already had access.
/// </summary>
public sealed record AgeVerificationResult(string RedirectUrl);
