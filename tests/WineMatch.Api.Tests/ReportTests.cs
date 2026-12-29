using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Social;
using WineMatch.Api.Models.V1;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

public sealed class ReportTests(ApiFactory factory) : IClassFixture<ApiFactory>
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task ReportedPost_IsQueuedForTheAdmins_AndRemoveDeletesItAsTheAuthorWould()
    {
        var (author, reporter, admin) = (NewUser(), NewUser(), NewUser());
        factory.Profiles.AddProfile(NewProfile(author, "Autore"));
        factory.Profiles.AddProfile(NewProfile(reporter, "Chi segnala"));
        var post = await factory.Social.CreatePostAsync(author, new CreatePostDto(Guid.NewGuid(), Guid.NewGuid(), null, null, "Testo", null, null, 10, 10), Ct);
        var request = new CreateReportV1Request("Post", post.Id.ToString(), null, author, "Spam", "nota", "Testo", null);

        var created = await ReadAsync<ReportCreatedResult>(await SendAsync(HttpMethod.Post, "/api/v1/reports", factory.SessionCookie(reporter), request));
        var again = await ReadAsync<ReportCreatedResult>(await SendAsync(HttpMethod.Post, "/api/v1/reports", factory.SessionCookie(reporter), request));
        var forUser = await SendAsync(HttpMethod.Get, "/api/v1/admin/reports", factory.SessionCookie(reporter));
        var queue = await ReadAsync<ReportPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/admin/reports?pageSize=50", AdminCookie(admin)));
        var reviewed = await ReadAsync<ReportResult>(await SendAsync(HttpMethod.Post, $"/api/v1/admin/reports/{created.Id}/review", AdminCookie(admin), new ReviewReportV1Request("Remove")));
        var gone = await SendAsync(HttpMethod.Get, $"/api/v1/posts/{post.Id}", factory.SessionCookie(author));

        Assert.Equal((created.Id, "Open"), (again.Id, created.Status));
        Assert.Equal(HttpStatusCode.Forbidden, forUser.StatusCode);
        var queued = Assert.Single(queue.Items, r => r.Id == created.Id);
        Assert.Equal(("Chi segnala", "Autore", "Testo"), (queued.ReporterName, queued.OwnerName, queued.Excerpt));
        Assert.Equal("ActionTaken", reviewed.Status);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);
    }

    [Fact]
    public async Task Remove_OnAProfile_IsUnsupported_Resolve_IsAccepted_AndBadFieldsAreRejected()
    {
        var (owner, reporter, admin) = (NewUser(), NewUser(), NewUser());
        var created = await ReadAsync<ReportCreatedResult>(await SendAsync(HttpMethod.Post, "/api/v1/reports", factory.SessionCookie(reporter), new CreateReportV1Request("Profile", owner, null, owner, "FakeProfile", null, null, null)));

        var remove = await SendAsync(HttpMethod.Post, $"/api/v1/admin/reports/{created.Id}/review", AdminCookie(admin), new ReviewReportV1Request("Remove"));
        var resolve = await ReadAsync<ReportResult>(await SendAsync(HttpMethod.Post, $"/api/v1/admin/reports/{created.Id}/review", AdminCookie(admin), new ReviewReportV1Request("Resolve")));
        var invalid = await SendAsync(HttpMethod.Post, "/api/v1/reports", factory.SessionCookie(reporter), new CreateReportV1Request("Song", "x", null, owner, "Boring", null, null, null));
        var self = await SendAsync(HttpMethod.Post, "/api/v1/reports", factory.SessionCookie(owner), new CreateReportV1Request("Profile", owner, null, owner, "Spam", null, null, null));

        Assert.Contains("REPORT_REMOVAL_UNSUPPORTED", await remove.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal("ActionTaken", resolve.Status);
        Assert.Contains("VALIDATION_FAILED", await invalid.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Contains("REPORT_SELF", await self.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    private string AdminCookie(string userId)
    {
        return factory.SessionCookie(userId, WineMatchRoles.User, WineMatchRoles.Admin);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static ProfileDto NewProfile(string userId, string name)
    {
        return new ProfileDto(userId, name, new DateOnly(1990, 1, 1), null, new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string cookie, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", cookie);
        request.Headers.Add("X-CSRF", "1");
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body, Json), Encoding.UTF8, "application/json");
        }

        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }
}
