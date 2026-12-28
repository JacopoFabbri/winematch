namespace WineMatch.ServiceDefaults.Security;

/// <summary>
/// Realm roles of WineMatch. The realm is open to registration: a new account enters the application only with one
/// of the <see cref="Access"/> roles, granted after the age check (18+).
/// </summary>
public static class WineMatchRoles
{
    /// <summary>Granted after the age check; the test accounts get it from the administrator.</summary>
    public const string User = "winematch-user";

    public const string Admin = "winematch-admin";

    /// <summary>Roles that open the application: any one of them is enough.</summary>
    public static readonly IReadOnlyList<string> Access = [User, Admin];
}
