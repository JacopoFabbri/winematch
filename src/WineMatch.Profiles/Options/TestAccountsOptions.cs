namespace WineMatch.Profiles.Options;

/// <summary>
/// Keycloak ids of the test accounts Prova and Prova2. When both are set (development: fixed ids of the imported
/// realm) their profile and card are created at startup; in production the admin loads them once through the gateway.
/// </summary>
public sealed class TestAccountsOptions
{
    public const string SectionName = "TestAccounts";

    public string? ProvaUserId { get; set; }

    public string? Prova2UserId { get; set; }
}
