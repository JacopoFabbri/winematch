namespace WineMatch.Api.Options;

/// <summary>
/// Keycloak ids of Prova and Prova2. Set in development (fixed ids of the imported realm): their photos and posts are
/// loaded at startup. Empty in production, where the admin loads them once.
/// </summary>
public sealed class TestAccountsOptions
{
    public const string SectionName = "TestAccounts";

    public string? ProvaUserId { get; set; }

    public string? Prova2UserId { get; set; }
}
