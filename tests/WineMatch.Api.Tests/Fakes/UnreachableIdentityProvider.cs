using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>Keycloak down: the discovery fails like the real manager does, and so does every backchannel call.</summary>
public sealed class UnreachableIdentityProvider : HttpMessageHandler, IConfigurationManager<OpenIdConnectConfiguration>
{
    public Task<OpenIdConnectConfiguration> GetConfigurationAsync(CancellationToken cancel) =>
        throw new InvalidOperationException("IDX20803: Unable to obtain configuration.");

    public void RequestRefresh()
    {
    }

    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
        throw new HttpRequestException("Connection refused");
}
