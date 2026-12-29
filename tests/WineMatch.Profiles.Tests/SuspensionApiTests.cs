using System.Net;
using System.Net.Http.Json;
using WineMatch.Profiles.Models;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Profiles.Tests;

public sealed class SuspensionApiTests : IClassFixture<ProfilesFactory>
{
    private readonly ProfilesFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public SuspensionApiTests(ProfilesFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Suspension_IsFoundUntilReactivated_AndIsIdempotent()
    {
        var client = _factory.CreateClient();
        var (anna, bruno) = (User(), User());

        (await SuspendAsync(client, anna, "admin")).EnsureSuccessStatusCode();
        (await SuspendAsync(client, anna, "admin2")).EnsureSuccessStatusCode();
        var suspended = await LookupAsync(client, anna, bruno);
        (await client.DeleteAsync(Url(anna), Ct)).EnsureSuccessStatusCode();
        (await client.DeleteAsync(Url(anna), Ct)).EnsureSuccessStatusCode();
        var after = await LookupAsync(client, anna, bruno);

        Assert.Equal([anna], suspended);
        Assert.Empty(after);
    }

    [Fact]
    public async Task SuspendingYourself_OrWithoutTheAdmin_IsRejected()
    {
        var client = _factory.CreateClient();
        var admin = User();

        var self = await SuspendAsync(client, admin, admin);
        var nobody = await SuspendAsync(client, admin, null);

        Assert.Equal((HttpStatusCode.BadRequest, ErrorCodes.SuspendSelf), (self.StatusCode, await ProblemReader.CodeAsync(self)));
        Assert.Equal(["suspendedBy"], await ProblemReader.ProblemKeysAsync(nobody));
        Assert.Empty(await LookupAsync(client, admin));
    }

    [Fact]
    public async Task Suspension_GoesWithTheUserData()
    {
        var client = _factory.CreateClient();
        var anna = User();
        await SuspendAsync(client, anna, "admin");

        var deletion = await (await client.DeleteAsync($"internal/profiles/users/{anna}/data", Ct)).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(1, deletion!.Suspensions);
        Assert.Empty(await LookupAsync(client, anna));
    }

    [Fact]
    public async Task PhotoOwner_IsFoundFromTheIdAlone()
    {
        var client = _factory.CreateClient();
        var anna = User();
        var photo = await _factory.Photos.AddAsync(anna, new AddProfilePhotoRequest(Guid.NewGuid(), 100, 100), ProfilePhoto.MaxPerUser, DateTimeOffset.UtcNow, Ct);

        var owner = await client.GetFromJsonAsync<ProfilePhotoOwner>($"internal/photo-owners/{photo!.Id}", Json.Options, Ct);
        var missing = await client.GetAsync($"internal/photo-owners/{Guid.NewGuid()}", Ct);

        Assert.Equal(new ProfilePhotoOwner(photo.Id, anna), owner);
        Assert.Equal(ErrorCodes.ProfilePhotoNotFound, await ProblemReader.CodeAsync(missing));
    }

    private static Task<HttpResponseMessage> SuspendAsync(HttpClient client, string userId, string? by)
    {
        return client.PutAsJsonAsync(Url(userId), new SuspendRequest(by), Json.Options, Ct);
    }

    private static async Task<IReadOnlyList<string>> LookupAsync(HttpClient client, params string[] userIds)
    {
        var response = await client.PostAsJsonAsync("internal/suspensions/lookup", new SuspensionLookupRequest(userIds), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<SuspendedUsers>(Json.Options, Ct))!.UserIds;
    }

    private static string Url(string userId)
    {
        return $"internal/suspensions/users/{userId}";
    }

    private static string User()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }
}
