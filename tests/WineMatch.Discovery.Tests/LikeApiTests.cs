using System.Net;
using System.Net.Http.Json;
using WineMatch.Discovery.Models;
using WineMatch.ServiceDefaults.Contracts;

namespace WineMatch.Discovery.Tests;

public sealed class LikeApiTests : IClassFixture<DiscoveryFactory>
{
    private readonly DiscoveryFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public LikeApiTests(DiscoveryFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Like_ShowsInReceived_IsIdempotent_AndCanBeTakenBack()
    {
        var client = _factory.CreateClient();
        var from = await AddUserAsync(client);
        var to = await AddUserAsync(client);

        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Like(from, to), null, Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.PutAsync(Like(from, to), null, Ct)).StatusCode);

        var state = await client.GetFromJsonAsync<LikeState>(Like(from, to), Json.Options, Ct);
        var received = await client.GetFromJsonAsync<ReceivedLikePage>($"internal/discovery/users/{to}/likes/received", Json.Options, Ct);
        Assert.True(state!.Liked);
        Assert.Equal(1, received!.Total);
        Assert.Equal(from, Assert.Single(received.Items).UserId);

        Assert.Single(_factory.Publisher.OfType<TasteLiked>(), l => l.LikerId == from && l.TargetId == to);

        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Like(from, to), Ct)).StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, (await client.DeleteAsync(Like(from, to), Ct)).StatusCode);
        Assert.Single(_factory.Publisher.OfType<TasteUnliked>(), l => l.LikerId == from && l.TargetId == to);
        var after = await client.GetFromJsonAsync<ReceivedLikePage>($"internal/discovery/users/{to}/likes/received", Json.Options, Ct);
        Assert.Equal(0, after!.Total);
    }

    [Fact]
    public async Task Like_AlsoMarksTheCardSeen_AndUnlikeDoesNotBringItBack()
    {
        var client = _factory.CreateClient();
        var from = await AddUserAsync(client);
        var to = await AddUserAsync(client);

        (await client.PutAsync(Like(from, to), null, Ct)).EnsureSuccessStatusCode();
        (await client.DeleteAsync(Like(from, to), Ct)).EnsureSuccessStatusCode();

        Assert.Contains(to, _factory.State.SeenBy(from));
    }

    [Fact]
    public async Task LikeYourself_IsRejected()
    {
        var client = _factory.CreateClient();
        var user = await AddUserAsync(client);

        var response = await client.PutAsync(Like(user, user), null, Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("CANNOT_LIKE_SELF", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task LikeSomeoneWithoutProfile_IsNotFound()
    {
        var client = _factory.CreateClient();
        var user = await AddUserAsync(client);

        var response = await client.PutAsync(Like(user, Builders.NewUser()), null, Ct);

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("PROFILE_NOT_FOUND", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Received_IsNewestFirstAndPaged()
    {
        var client = _factory.CreateClient();
        var to = await AddUserAsync(client);
        List<string> likers = [];
        for (var i = 0; i < 3; i++)
        {
            var from = await AddUserAsync(client);
            (await client.PutAsync(Like(from, to), null, Ct)).EnsureSuccessStatusCode();
            likers.Add(from);
            await Task.Delay(5, Ct);
        }

        var page = await client.GetFromJsonAsync<ReceivedLikePage>($"internal/discovery/users/{to}/likes/received?page=1&pageSize=2", Json.Options, Ct);

        Assert.Equal(3, page!.Total);
        Assert.Equal([likers[2], likers[1]], page.Items.Select(i => i.UserId));
    }

    private async Task<string> AddUserAsync(HttpClient client)
    {
        var userId = Builders.NewUser();
        _factory.Profiles.Put(Builders.Snapshot(userId, drinks: [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()]));
        (await client.GetAsync($"internal/discovery/users/{userId}/settings", Ct)).EnsureSuccessStatusCode();
        return userId;
    }

    private static string Like(string from, string to)
    {
        return $"internal/discovery/users/{from}/likes/{to}";
    }
}
