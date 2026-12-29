using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Tests;

/// <summary>A block keeps the two users apart everywhere they could meet, in both directions.</summary>
public sealed class BlockTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    public async Task Block_HidesTheProfile_ThePoolCard_TheLike_AndTheChat_BothWays_UntilUnblocked()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        factory.Profiles.AddProfile(NewProfile(anna, "Anna"));
        factory.Profiles.AddProfile(NewProfile(bruno, "Bruno"));
        var chat = (await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Post, "/api/v1/chats", anna, new StartChatV1Request(bruno)))).Chat.Id;
        await SendAsync(HttpMethod.Put, $"/api/v1/likes/{bruno}", anna);
        factory.Discovery.SetPool(bruno, new PoolPickDto(anna, 80, "Similar"));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Put, $"/api/v1/blocks/{anna}", bruno)).StatusCode);

        var profileForAnna = await SendAsync(HttpMethod.Get, $"/api/v1/profiles/{bruno}", anna);
        var profileForBruno = await SendAsync(HttpMethod.Get, $"/api/v1/profiles/{anna}", bruno);
        var like = await SendAsync(HttpMethod.Put, $"/api/v1/likes/{bruno}", anna);
        var pool = await ReadAsync<PoolPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/pool", bruno));
        var received = await ReadAsync<ReceivedLikePageResult>(await SendAsync(HttpMethod.Get, "/api/v1/likes/received", bruno));
        var chats = await ReadAsync<ChatPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/chats", anna));
        var message = await SendAsync(HttpMethod.Post, $"/api/v1/chats/{chat}/messages", anna, new SendChatMessageV1Request(Guid.NewGuid(), "Application", 0, [1], null));
        var newChat = await SendAsync(HttpMethod.Post, "/api/v1/chats", anna, new StartChatV1Request(bruno));
        var blocked = await ReadAsync<FollowPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/blocks", bruno));

        Assert.Equal(HttpStatusCode.NotFound, profileForAnna.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, profileForBruno.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, like.StatusCode);
        Assert.Empty(pool.Items);
        Assert.Empty(received.Items);
        Assert.Empty(chats.Items);
        Assert.Contains("CONVERSATION_NOT_FOUND", await message.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, newChat.StatusCode);
        Assert.Equal(("Anna", 1), (Assert.Single(blocked.Items).DisplayName, blocked.Total));

        Assert.Equal(HttpStatusCode.NoContent, (await SendAsync(HttpMethod.Delete, $"/api/v1/blocks/{anna}", bruno)).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(HttpMethod.Get, $"/api/v1/profiles/{anna}", bruno)).StatusCode);
        Assert.Single((await ReadAsync<ChatPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/chats", anna))).Items);
    }

    [Fact]
    public async Task BlockYourself_KeepsTheProfilesCode()
    {
        var anna = NewUser();

        var response = await SendAsync(HttpMethod.Put, $"/api/v1/blocks/{anna}", anna);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("BLOCK_SELF", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    private static string NewUser()
    {
        return "user-" + Guid.NewGuid().ToString("N");
    }

    private static ProfileDto NewProfile(string userId, string name)
    {
        return new ProfileDto(userId, name, new DateOnly(1990, 1, 1), null, new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, string userId, object? body = null)
    {
        var request = new HttpRequestMessage(method, url);
        request.Headers.Add("Cookie", factory.SessionCookie(userId));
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
