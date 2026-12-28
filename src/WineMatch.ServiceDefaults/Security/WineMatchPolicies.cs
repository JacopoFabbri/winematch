namespace WineMatch.ServiceDefaults.Security;

/// <summary>Authorization policies, named by capability and built on <see cref="WineMatchRoles"/>.</summary>
public static class WineMatchPolicies
{
    public const string Admin = "admin";

    /// <summary>
    /// Any session of the realm, with or without a WineMatch role: only for what an account without access may do
    /// (e.g. the age check).
    /// </summary>
    public const string Account = "account";
}
