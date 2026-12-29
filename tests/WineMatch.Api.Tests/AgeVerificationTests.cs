using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class AgeVerificationTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string NoAppRole = "offline_access";

    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task AccountWithoutAccess_PassesTheCheck_GetsTheUserRole_AndLogsInAgain()
    {
        var user = NewUser();
        var cookie = factory.SessionCookie(user, NoAppRole);

        var start = await StartAsync(cookie);
        var callback = await GetAsync(PathAndQuery(start.RedirectUrl), cookie);

        Assert.Contains("/api/v1/age-verification/callback", start.RedirectUrl, StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.StartsWith("/api/v1/auth/login", callback.Headers.Location!.OriginalString, StringComparison.Ordinal);
        Assert.Contains(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
    }

    [Fact]
    public async Task StateOfAnotherAccount_OrRefusal_GoesBackToTheNoAccessPage_WithoutTheRole()
    {
        var (owner, other) = (NewUser(), NewUser());
        var start = await StartAsync(factory.SessionCookie(owner, NoAppRole));
        var stolen = await GetAsync(PathAndQuery(start.RedirectUrl), factory.SessionCookie(other, NoAppRole));
        var refused = await GetAsync(PathAndQuery(start.RedirectUrl).Replace("outcome=adult", "outcome=minor", StringComparison.Ordinal), factory.SessionCookie(owner, NoAppRole));
        var member = await StartAsync(factory.SessionCookie(NewUser()));

        Assert.Equal("/no-access?error=AGE_VERIFICATION_STATE_INVALID", stolen.Headers.Location!.OriginalString);
        Assert.Equal("/no-access?error=AGE_VERIFICATION_REFUSED", refused.Headers.Location!.OriginalString);
        Assert.DoesNotContain(factory.Identity.GrantedRoles, IsOwnerOrOther);
        Assert.Equal("/", member.RedirectUrl);

        bool IsOwnerOrOther(string grant)
        {
            return grant.StartsWith(owner, StringComparison.Ordinal) || grant.StartsWith(other, StringComparison.Ordinal);
        }
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static string PathAndQuery(string url)
    {
        return new Uri(url).PathAndQuery;
    }

    private async Task<AgeVerificationStartResult> StartAsync(string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/age-verification");
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-CSRF", "1");
        var response = await factory.CreateNoRedirectClient().SendAsync(request, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AgeVerificationStartResult>(Json, Ct))!;
    }

    private async Task<HttpResponseMessage> GetAsync(string url, string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("Cookie", cookie);
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }
}
