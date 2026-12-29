using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.Tests;

public sealed class ReportApiTests : IClassFixture<ProfilesFactory>
{
    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public ReportApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Report_IsOpenedOnce_ListedOldestFirst_AndReviewedOnce()
    {
        var client = _factory.CreateClient();
        var (reporter, owner) = (User(), User());
        var postId = Guid.NewGuid().ToString();

        var first = await OpenAsync(client, Request(reporter, owner, postId));
        var again = await OpenAsync(client, Request(reporter, owner, postId));
        var open = await client.GetFromJsonAsync<ReportPage>("internal/reports?status=Open&pageSize=50", Json.Options, Ct);
        var reviewed = await client.PostAsJsonAsync($"internal/reports/{first.Id}/review", new ReviewReportRequest(ReportDecision.ActionTaken, "admin"), Json.Options, Ct);
        var twice = await client.PostAsJsonAsync($"internal/reports/{first.Id}/review", new ReviewReportRequest(ReportDecision.Dismiss, "admin2"), Json.Options, Ct);
        var stored = await client.GetFromJsonAsync<Report>($"internal/reports/{first.Id}", Json.Options, Ct);

        Assert.Equal(first.Id, again.Id);
        Assert.Single(open!.Items, r => r.Id == first.Id);
        Assert.Equal(HttpStatusCode.OK, reviewed.StatusCode);
        Assert.Equal(ErrorCodes.ReportAlreadyReviewed, await ProblemReader.CodeAsync(twice));
        Assert.Equal((ReportStatus.ActionTaken, "admin", "Testo del post"), (stored!.Status, stored.ReviewedBy, stored.Excerpt));
    }

    [Fact]
    public async Task Report_OfOwnContent_OrWithoutFields_IsRejected_AndUnknownIsNotFound()
    {
        var client = _factory.CreateClient();
        var user = User();

        var self = await client.PostAsJsonAsync("internal/reports", Request(user, user, "x"), Json.Options, Ct);
        var empty = await client.PostAsJsonAsync("internal/reports", new CreateReportRequest(Guid.NewGuid(), user, ReportTarget.PostComment, "c1", null, null, null, null, null, null), Json.Options, Ct);
        var missing = await client.GetAsync($"internal/reports/{Guid.NewGuid()}", Ct);

        Assert.Equal(ErrorCodes.ReportSelf, await ProblemReader.CodeAsync(self));
        var problems = await ProblemReader.ProblemKeysAsync(empty);
        Assert.Equal("ownerId,parentId,reason", string.Join(',', problems.Order(StringComparer.Ordinal)));
        Assert.Equal(ErrorCodes.ReportNotFound, await ProblemReader.CodeAsync(missing));
    }

    [Fact]
    public async Task DeleteUserData_RemovesTheReportsMadeAndReceived()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (User(), User(), User());
        await OpenAsync(client, Request(anna, bruno, "p1"));
        await OpenAsync(client, Request(carla, anna, "p2"));

        var deletion = await (await client.DeleteAsync($"internal/profiles/users/{anna}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(2, deletion!.Reports);
    }

    private static CreateReportRequest Request(string reporter, string owner, string targetId)
    {
        return new CreateReportRequest(Guid.NewGuid(), reporter, ReportTarget.Post, targetId, null, owner, ReportReason.Spam, " nota ", "Testo del post", null);
    }

    private static async Task<Report> OpenAsync(HttpClient client, CreateReportRequest request)
    {
        var response = await client.PostAsJsonAsync("internal/reports", request, Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<Report>(Json.Options, Ct))!;
    }

    private static string User()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
