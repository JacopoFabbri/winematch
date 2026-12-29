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

    private static DateOnly Today
    {
        get
        {
            return DateOnly.FromDateTime(DateTime.UtcNow);
        }
    }

    [Fact]
    public async Task AdultDeclaration_IsSaved_GrantsTheUserRole_AndLogsInAgain()
    {
        var user = NewUser();
        var cookie = factory.SessionCookie(user, NoAppRole);
        var birthDate = Today.AddYears(-30);

        var response = await DeclareAsync(cookie, birthDate, adult: true);
        var result = await response.Content.ReadFromJsonAsync<AgeVerificationResult>(Json, Ct);
        var saved = await GetAsync(cookie);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("/api/v1/auth/login?returnUrl=%2F", result!.RedirectUrl);
        Assert.Contains(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
        Assert.Equal(birthDate, (await saved.Content.ReadFromJsonAsync<AgeDeclarationResult>(Json, Ct))!.BirthDate);
    }

    [Fact]
    public async Task UnderEighteen_OrBoxNotTicked_IsRefusedField_ByField_WithoutTheRole()
    {
        var user = NewUser();
        var cookie = factory.SessionCookie(user, NoAppRole);

        var minor = await DeclareAsync(cookie, Today.AddYears(-18).AddDays(1), adult: true);
        var unticked = await DeclareAsync(cookie, Today.AddYears(-30), adult: false);

        Assert.Equal(HttpStatusCode.BadRequest, minor.StatusCode);
        Assert.Contains("\"key\":\"birthDate\"", await minor.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.BadRequest, unticked.StatusCode);
        Assert.Contains("\"key\":\"adult\"", await unticked.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.DoesNotContain(user + ":" + WineMatchRoles.User, factory.Identity.GrantedRoles);
        Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(cookie)).StatusCode);
    }

    [Fact]
    public async Task EighteenToday_IsAnAdult()
    {
        var response = await DeclareAsync(factory.SessionCookie(NewUser(), NoAppRole), Today.AddYears(-18), adult: true);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task AccountWithAccess_GoesHome_WithoutDeclaringAgain()
    {
        var response = await DeclareAsync(factory.SessionCookie(NewUser()), birthDate: null, adult: false);

        Assert.Equal("/", (await response.Content.ReadFromJsonAsync<AgeVerificationResult>(Json, Ct))!.RedirectUrl);
    }

    [Fact]
    public async Task WithoutTheIdentityAdminApi_NothingIsSaved()
    {
        var cookie = factory.SessionCookie(NewUser(), NoAppRole);
        factory.Identity.Available = false;
        try
        {
            var response = await DeclareAsync(cookie, Today.AddYears(-30), adult: true);

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, (await GetAsync(cookie)).StatusCode);
        }
        finally
        {
            factory.Identity.Available = true;
        }
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private async Task<HttpResponseMessage> DeclareAsync(string cookie, DateOnly? birthDate, bool adult)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/v1/age-verification/declaration")
        {
            Content = JsonContent.Create(new DeclareAgeV1Request(birthDate, adult), options: Json),
        };
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-CSRF", "1");
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private async Task<HttpResponseMessage> GetAsync(string cookie)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/age-verification/declaration");
        request.Headers.Add("Cookie", cookie);
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }
}
