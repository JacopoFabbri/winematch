using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Security;

internal sealed class GatewayOidcEvents : OpenIdConnectEvents
{
    /// <summary>Where the browser lands when Keycloak reports an error or the user cancels the login.</summary>
    internal const string LoginFailedRedirect = "/login?error=" + ErrorCodes.LoginFailed;

    /// <summary>Where the browser lands when the login cannot start because Keycloak does not answer.</summary>
    internal const string LoginUnavailableRedirect = "/login?error=" + ErrorCodes.LoginUnavailable;

    /// <summary>Where the browser lands after the logout on Keycloak.</summary>
    internal const string SignedOutRedirect = "/login";

    /// <summary>
    /// Keeps only the id token in the session: Keycloak needs it as <c>id_token_hint</c> to end its
    /// session without asking for confirmation. Access and refresh tokens are not needed by the gateway.
    /// </summary>
    public override Task TokenValidated(TokenValidatedContext context)
    {
        context.Properties?.StoreTokens([NewIdToken(context.SecurityToken.RawData)]);
        return Task.CompletedTask;
    }

    public override Task RemoteFailure(RemoteFailureContext context)
    {
        context.Response.Redirect(LoginFailedRedirect);
        context.HandleResponse();
        return Task.CompletedTask;
    }

    /// <summary>
    /// Logout is a <c>fetch</c> call (it needs the CSRF header), which cannot follow a redirect to Keycloak:
    /// the end-session URL is returned as JSON and the frontend navigates to it.
    /// <c>client_id</c> is always sent: without it and without <c>id_token_hint</c> (a session that lost its id token)
    /// Keycloak cannot validate <c>post_logout_redirect_uri</c> and stops on its own error page.
    /// </summary>
    public override async Task RedirectToIdentityProviderForSignOut(RedirectContext context)
    {
        context.ProtocolMessage.ClientId = context.Options.ClientId;
        context.Response.StatusCode = StatusCodes.Status200OK;
        await context.Response.WriteAsJsonAsync(LogoutResult.From(context.ProtocolMessage.CreateLogoutRequestUrl()));
        context.HandleResponse();
    }

    /// <summary>
    /// Back from Keycloak's end-session endpoint. The logout URL carries no <c>state</c> (it is handed to the frontend
    /// as JSON), so the handler has no redirect of its own and would answer an empty page: send the browser to the login.
    /// </summary>
    public override Task SignedOutCallbackRedirect(RemoteSignOutContext context)
    {
        context.Response.Redirect(SignedOutRedirect);
        context.HandleResponse();
        return Task.CompletedTask;
    }

    private static AuthenticationToken NewIdToken(string value)
    {
        return new() { Name = OpenIdConnectParameterNames.IdToken, Value = value };
    }
}
