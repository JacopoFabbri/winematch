using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.Tests;

public sealed class FollowApiTests : IClassFixture<ProfilesFactory>
{
    private static readonly City Milano = new("R44915", "Milano", "Lombardia", "it", 45.46, 9.19);

    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public FollowApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Request_IsPending_UntilAccepted_ThenThePrivatePartIsVisible()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"));

        var requested = await RelationAsync(await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct));
        var again = await RelationAsync(await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct));
        var requests = await client.GetFromJsonAsync<FollowPage>($"internal/follows/users/{bruno}/requests", Json.Options, Ct);
        var accepted = await client.PostAsync($"internal/follows/users/{bruno}/requests/{anna}/accept", null, Ct);
        var relation = await client.GetFromJsonAsync<RelationView>($"internal/follows/relation?viewerId={anna}&ownerId={bruno}", Json.Options, Ct);
        var reverse = await client.GetFromJsonAsync<RelationView>($"internal/follows/relation?viewerId={bruno}&ownerId={anna}", Json.Options, Ct);
        var counts = await client.GetFromJsonAsync<FollowCounts>($"internal/follows/users/{bruno}/counts", Json.Options, Ct);

        Assert.Equal(new RelationView("Pending", "None", false), requested);
        Assert.Equal(requested, again);
        Assert.Equal(anna, Assert.Single(requests!.Items).UserId);
        Assert.Equal("Anna", requests.Items[0].DisplayName);
        Assert.Equal(HttpStatusCode.NoContent, accepted.StatusCode);
        Assert.Equal(new RelationView("Accepted", "None", true), relation);
        Assert.Equal(new RelationView("None", "Accepted", false), reverse);
        Assert.Equal(new FollowCounts(1, 0, 0), counts);
        // One notification for the request, not for the repeated call.
        Assert.Single(_factory.Publisher.Messages.OfType<FollowRequested>(), m => m.FollowerId == anna && m.FolloweeId == bruno);
    }

    [Fact]
    public async Task Self_OrUnknownProfile_IsRejected_AndAcceptWithoutRequest_IsNotFound()
    {
        var client = _factory.CreateClient();
        var anna = await NewProfileAsync("Anna");

        var self = await client.PutAsync($"internal/follows/users/{anna}/following/{anna}", null, Ct);
        var nobody = await client.PutAsync($"internal/follows/users/{anna}/following/nobody-{Guid.NewGuid()}", null, Ct);
        var noProfile = await client.PutAsync($"internal/follows/users/admin-{Guid.NewGuid()}/following/{anna}", null, Ct);
        var accept = await client.PostAsync($"internal/follows/users/{anna}/requests/nobody/accept", null, Ct);

        Assert.Equal(ErrorCodes.FollowSelf, await ProblemReader.CodeAsync(self));
        Assert.Equal(ErrorCodes.ProfileNotFound, await ProblemReader.CodeAsync(nobody));
        Assert.Equal(ErrorCodes.ProfileNotFound, await ProblemReader.CodeAsync(noProfile));
        Assert.Equal(HttpStatusCode.NotFound, accept.StatusCode);
        Assert.Equal(ErrorCodes.FollowRequestNotFound, await ProblemReader.CodeAsync(accept));
    }

    [Fact]
    public async Task WithdrawnOrDeclinedRequest_RetractsTheNotification_RemovedFollowerLosesAccess()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"), await NewProfileAsync("Carla"));
        await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct);
        await client.PutAsync($"internal/follows/users/{carla}/following/{bruno}", null, Ct);

        await client.DeleteAsync($"internal/follows/users/{anna}/following/{bruno}", Ct);
        await client.DeleteAsync($"internal/follows/users/{bruno}/requests/{carla}", Ct);
        await client.PutAsync($"internal/follows/users/{anna}/following/{bruno}", null, Ct);
        await client.PostAsync($"internal/follows/users/{bruno}/requests/{anna}/accept", null, Ct);
        var removed = await client.DeleteAsync($"internal/follows/users/{bruno}/followers/{anna}", Ct);
        var relation = await client.GetFromJsonAsync<RelationView>($"internal/follows/relation?viewerId={anna}&ownerId={bruno}", Json.Options, Ct);

        var withdrawn = _factory.Publisher.Messages.OfType<FollowRequestWithdrawn>().Where(m => m.FolloweeId == bruno).Select(m => m.FollowerId).Order().ToList();
        Assert.Equal(new[] { anna, carla }.Order().ToList(), withdrawn);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(new RelationView("None", "None", false), relation);
    }

    [Fact]
    public async Task Mutuals_AreOnlyTheAcceptedFollowsInBothDirections()
    {
        var client = _factory.CreateClient();
        var (anna, bruno, carla) = (await NewProfileAsync("Anna"), await NewProfileAsync("Bruno"), await NewProfileAsync("Carla"));
        await FollowAcceptedAsync(client, anna, bruno);
        await FollowAcceptedAsync(client, bruno, anna);
        await FollowAcceptedAsync(client, anna, carla);

        var mutuals = await client.GetFromJsonAsync<List<FollowUser>>($"internal/follows/users/{anna}/mutuals", Json.Options, Ct);
        var following = await client.GetFromJsonAsync<UserIdList>($"internal/follows/users/{anna}/following-ids", Json.Options, Ct);

        Assert.Equal(bruno, Assert.Single(mutuals!).UserId);
        Assert.Equal(new[] { bruno, carla }.Order().ToList(), following!.UserIds.ToList());
    }

    [Fact]
    public async Task Photos_AreLimited_TheFirstIsTheAvatar_AndDeletingCompactsTheOrder()
    {
        var client = _factory.CreateClient();
        var anna = await NewProfileAsync("Anna");
        var ids = Enumerable.Range(0, ProfilePhoto.MaxPerUser).Select(_ => Guid.NewGuid()).ToList();
        foreach (var id in ids)
        {
            (await client.PostAsJsonAsync($"internal/profiles/{anna}/photos", new AddProfilePhotoRequest(id, 800, 600), Json.Options, Ct)).EnsureSuccessStatusCode();
        }

        var repeated = await client.PostAsJsonAsync($"internal/profiles/{anna}/photos", new AddProfilePhotoRequest(ids[0], 800, 600), Json.Options, Ct);
        var tooMany = await client.PostAsJsonAsync($"internal/profiles/{anna}/photos", new AddProfilePhotoRequest(Guid.NewGuid(), 800, 600), Json.Options, Ct);
        var badSize = await client.PostAsJsonAsync($"internal/profiles/{anna}/photos", new AddProfilePhotoRequest(Guid.NewGuid(), 0, 600), Json.Options, Ct);
        var primary = await client.PostAsync($"internal/profiles/{anna}/photos/{ids[3]}/primary", null, Ct);
        var deleted = await client.DeleteAsync($"internal/profiles/{anna}/photos/{ids[0]}", Ct);
        var missing = await client.DeleteAsync($"internal/profiles/{anna}/photos/{ids[0]}", Ct);
        var list = await client.GetFromJsonAsync<List<ProfilePhotoView>>($"internal/profiles/{anna}/photos", Json.Options, Ct);

        Assert.Equal(HttpStatusCode.OK, repeated.StatusCode);
        Assert.Equal(HttpStatusCode.Conflict, tooMany.StatusCode);
        Assert.Equal(ErrorCodes.ProfilePhotoLimitReached, await ProblemReader.CodeAsync(tooMany));
        Assert.Equal(ErrorCodes.ValidationFailed, await ProblemReader.CodeAsync(badSize));
        Assert.Equal(HttpStatusCode.OK, primary.StatusCode);
        Assert.Equal(HttpStatusCode.OK, deleted.StatusCode);
        Assert.Equal(ErrorCodes.ProfilePhotoNotFound, await ProblemReader.CodeAsync(missing));
        Assert.Equal(new[] { ids[3], ids[1], ids[2], ids[4], ids[5] }, list!.Select(p => p.Id));
        Assert.Equal(Enumerable.Range(0, 5), list!.Select(p => p.Position));
    }

    private async Task<string> NewProfileAsync(string name)
    {
        var userId = $"{name.ToLowerInvariant()}-{Guid.NewGuid():N}";
        var request = new SaveProfileRequest(name, new DateOnly(1995, 3, 2), null, Milano, null);
        (await _factory.CreateClient().PutAsJsonAsync($"internal/profiles/{userId}", request, Json.Options, Ct)).EnsureSuccessStatusCode();
        return userId;
    }

    private static async Task FollowAcceptedAsync(HttpClient client, string follower, string followee)
    {
        (await client.PutAsync($"internal/follows/users/{follower}/following/{followee}", null, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsync($"internal/follows/users/{followee}/requests/{follower}/accept", null, Ct)).EnsureSuccessStatusCode();
    }

    private static async Task<RelationView> RelationAsync(HttpResponseMessage response)
    {
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<RelationView>(Json.Options, Ct))!;
    }
}
