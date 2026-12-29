namespace WineMatch.Api.Options;

/// <summary>
/// The Keycloak admin API, used with the service account of the gateway's own client (<see cref="OidcOptions"/>):
/// deleting an account and granting the user role after the age check. The service account needs the
/// realm-management roles <c>manage-users</c> and <c>view-realm</c>. Disabled, both answer IDENTITY_UNAVAILABLE.
/// </summary>
public sealed class IdentityAdminOptions
{
    public const string SectionName = "IdentityAdmin";

    public bool Enabled { get; set; }
}
