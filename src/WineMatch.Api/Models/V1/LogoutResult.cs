namespace WineMatch.Api.Models.V1;

/// <summary>Keycloak end-session URL the frontend navigates to after the local session is closed.</summary>
public sealed record LogoutResult(string LogoutUrl)
{
    public static LogoutResult From(string logoutUrl)
    {
        return new(logoutUrl);
    }
}
