namespace WineMatch.ServiceDefaults.Security;

/// <summary>Claim names as emitted by Keycloak (inbound claim mapping is disabled).</summary>
public static class WineMatchClaims
{
    public const string Subject = "sub";
    public const string Roles = "roles";
    public const string PreferredUsername = "preferred_username";
    public const string Name = "name";
    public const string Email = "email";
}
