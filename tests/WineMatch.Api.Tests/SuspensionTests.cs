using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class SuspensionTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private const string Protected = "/api/v1/test/protected";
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
    public async Task Suspension_ClosesAnOpenSessionAtOnce_AndReactivationOpensItAgain()
    {
        var (user, admin) = (NewUser(), NewUser());
        var cookie = factory.SessionCookie(user);
        await factory.Profiles.DeclareAgeAsync(user, new DeclareAgeDto(new DateOnly(1990, 1, 1), true), Ct);
        // Also caches the "active" answer: the suspension must not wait for it to expire.
        var before = await SendAsync(HttpMethod.Get, Protected, cookie);

        var suspend = await SendAsync(HttpMethod.Put, Url(user), AdminCookie(admin));
        var during = await SendAsync(HttpMethod.Get, Protected, cookie);
        var me = await MeAsync(cookie);
        var account = await SendAsync(HttpMethod.Get, "/api/v1/test/account", cookie);
        var reactivate = await SendAsync(HttpMethod.Delete, Url(user), AdminCookie(admin));
        var after = await SendAsync(HttpMethod.Get, Protected, cookie);

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, suspend.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, during.StatusCode);
        Assert.Contains("ACCOUNT_SUSPENDED", await during.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal((true, false, true), (me.Authenticated, me.HasAccess, me.Suspended));
        // Logout, export and deletion of the account stay possible.
        Assert.Equal(HttpStatusCode.OK, account.StatusCode);
        Assert.Contains(user + ":" + WineMatchRoles.User, factory.Identity.RemovedRoles);
        Assert.Equal(HttpStatusCode.NoContent, reactivate.StatusCode);
        Assert.Contains(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
        Assert.Equal(HttpStatusCode.OK, after.StatusCode);
    }

    [Fact]
    public async Task SuspendedUser_CannotGetTheRoleBackWithTheAgeDeclaration()
    {
        var user = NewUser();
        await SendAsync(HttpMethod.Put, Url(user), AdminCookie(NewUser()));

        var response = await SendAsync(HttpMethod.Post, "/api/v1/age-verification/declaration", factory.SessionCookie(user, NoAppRole), new DeclareAgeV1Request(new DateOnly(1990, 1, 1), true));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("ACCOUNT_SUSPENDED", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
    }

    [Fact]
    public async Task Reactivation_WithoutTheAgeDeclaration_DoesNotGrantTheRole()
    {
        var user = NewUser();
        await SendAsync(HttpMethod.Put, Url(user), AdminCookie(NewUser()));

        var response = await SendAsync(HttpMethod.Delete, Url(user), AdminCookie(NewUser()));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        Assert.DoesNotContain(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
    }

    [Fact]
    public async Task OnlyAdminsSuspend_NotThemselves_AndASuspendedAdminIsOut()
    {
        var (admin, other) = (NewUser(), NewUser());

        var byUser = await SendAsync(HttpMethod.Put, Url(other), factory.SessionCookie(NewUser()));
        var self = await SendAsync(HttpMethod.Put, Url(admin), AdminCookie(admin));
        await SendAsync(HttpMethod.Put, Url(other), AdminCookie(admin));
        var bySuspendedAdmin = await SendAsync(HttpMethod.Get, "/api/v1/test/admin", AdminCookie(other));

        Assert.Equal(HttpStatusCode.Forbidden, byUser.StatusCode);
        Assert.Contains("SUSPEND_SELF", await self.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(admin + ":" + WineMatchRoles.User, factory.Identity.RemovedRoles);
        Assert.Contains("ACCOUNT_SUSPENDED", await bySuspendedAdmin.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task ProfilesDown_LocksNobodyOut()
    {
        factory.Profiles.FailSuspensionLookup = true;
        try
        {
            Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, Protected, factory.SessionCookie(NewUser()))).StatusCode);
        }
        finally
        {
            factory.Profiles.FailSuspensionLookup = false;
        }
    }

    private static string Url(string userId)
    {
        return $"/api/v1/admin/users/{userId}/suspension";
    }

    private string AdminCookie(string userId)
    {
        return factory.SessionCookie(userId, WineMatchRoles.User, WineMatchRoles.Admin);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private async Task<CurrentUserResult> MeAsync(string cookie)
    {
        return (await (await SendAsync(HttpMethod.Get, "/api/v1/auth/me", cookie)).Content.ReadFromJsonAsync<CurrentUserResult>(Json, Ct))!;
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string cookie, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-CSRF", "1");
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }

        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }
}
