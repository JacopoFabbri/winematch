using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using WineMatch.Api.Clients.IMPL;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Options;
using WineMatch.ServiceDefaults.Errors;
using WineMatch.ServiceDefaults.Models;

namespace WineMatch.Api.Tests;

/// <summary>The real clients against a stub handler: paths, escaping, and the JSON exactly as the services write it.</summary>
public sealed class ClientTests
{
    private static CancellationToken Ct => TestContext.Current.CancellationToken;

    [Fact]
    public async Task Catalog_Search_EscapesTheQuery_AndReadsEnumsAsStrings()
    {
        var stub = new StubHandler("""{"items":[{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","name":"Único","producer":"Vega Sicilia","style":null,"country":"ES","region":null,"abv":null,"status":"Approved"}],"page":1,"pageSize":20,"total":1}""");
        var client = new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });

        var page = await client.SearchAsync("ca' del bosco & co", DrinkCategory.Wine, 2, null, Ct);

        Assert.Equal("/internal/drinks?q=ca%27%20del%20bosco%20%26%20co&category=Wine&page=2", stub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(DrinkCategory.Wine, page.Items[0].Category);
        Assert.True(page.Items[0].IsApproved);
    }

    [Fact]
    public async Task Catalog_Problem_BecomesTheSameCode()
    {
        var stub = new StubHandler("""{"title":"Not Found","status":404,"code":"DRINK_NOT_FOUND","traceId":"x"}""", HttpStatusCode.NotFound, "application/problem+json");
        var client = new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.GetAsync(Guid.NewGuid(), Ct));

        Assert.Equal(ErrorCodes.DrinkNotFound, error.Code);
    }

    [Fact]
    public async Task Profiles_Vintage_EscapesTheUserId()
    {
        var stub = new StubHandler("""{"drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","position":1,"score":90,"note":null,"vintages":[{"year":2015,"score":97,"note":null}]}""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });
        var drink = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var entry = await client.SaveVintageAsync("a/b", drink, 2015, new TasteScoreDto(97, null), Ct);

        Assert.Equal("/internal/profiles/a%2Fb/card/6d6fefc5-cb95-5cce-957b-968bf463f6ab/vintages/2015", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Put, stub.Last.Method);
        Assert.Equal(2015, entry.Vintages[0].Year);
    }

    [Fact]
    public async Task Photon_ParsesCities_SkipsIncompleteOnes_AndCaches()
    {
        var stub = new StubHandler("""{"features":[{"geometry":{"coordinates":[9.1896346,45.4641943],"type":"Point"},"type":"Feature","properties":{"osm_type":"R","osm_id":44915,"name":"Milano","countrycode":"IT","state":"Lombardia","country":"Italia","type":"city"}},{"geometry":{"coordinates":[1,2]},"properties":{"osm_type":"N","osm_id":1,"name":"Senza paese"}}]}""");
        var options = Microsoft.Extensions.Options.Options.Create(new PlaceSearchOptions());
        var client = new PhotonPlaceSearchClient(new HttpClient(stub) { BaseAddress = new Uri("https://photon.test/") }, new MemoryCache(new MemoryCacheOptions()), options);

        var first = await client.SearchCitiesAsync("Milano", "it", Ct);
        var second = await client.SearchCitiesAsync(" milano ", "it", Ct);

        var milano = Assert.Single(first);
        Assert.Equal(("R44915", "IT", 45.4641943, 9.1896346), (milano.OsmId, milano.CountryCode, milano.Latitude, milano.Longitude));
        Assert.Contains("lang=default", stub.Last!.RequestUri!.Query, StringComparison.Ordinal);
        Assert.Same(first, second);
        Assert.Equal(1, stub.Calls);
    }

    [Fact]
    public async Task Photon_Down_IsPlaceSearchUnavailable()
    {
        var stub = new StubHandler("oops", HttpStatusCode.BadGateway, "text/plain");
        var client = new PhotonPlaceSearchClient(new HttpClient(stub) { BaseAddress = new Uri("https://photon.test/") }, new MemoryCache(new MemoryCacheOptions()), Microsoft.Extensions.Options.Options.Create(new PlaceSearchOptions()));

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.SearchCitiesAsync("Roma", "en", Ct));

        Assert.Equal(ErrorCodes.PlaceSearchUnavailable, error.Code);
    }

    [Fact]
    public async Task Discovery_Like_EscapesBothIds_AndUsesPut()
    {
        var stub = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var client = new DiscoveryClient(new HttpClient(stub) { BaseAddress = new Uri("http://discovery/") });

        await client.LikeAsync("a/b", "c d", Ct);

        Assert.Equal("/internal/discovery/users/a%2Fb/likes/c%20d", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Put, stub.Last.Method);
    }

    [Fact]
    public async Task Discovery_Pool_ReadsTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"items":[{"userId":"u2","affinity":82,"kind":"Similar"}]}""");
        var client = new DiscoveryClient(new HttpClient(stub) { BaseAddress = new Uri("http://discovery/") });

        var page = await client.GetPoolAsync("u1", 5, Ct);

        Assert.Equal("/internal/discovery/users/u1/pool", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal("?limit=5", stub.Last.RequestUri.Query);
        Assert.Equal(("u2", 82, "Similar"), (page.Items[0].UserId, page.Items[0].Affinity, page.Items[0].Kind));
    }

    [Fact]
    public async Task Discovery_Settings_ReadsTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"countryCode":"IT","cityOsmId":null,"cityName":null,"minAge":20,"maxAge":40,"genders":["Man"],"similarPercent":70,"isDefault":true}""");
        var client = new DiscoveryClient(new HttpClient(stub) { BaseAddress = new Uri("http://discovery/") });

        var settings = await client.GetSettingsAsync("u1", Ct);

        Assert.Equal("/internal/discovery/users/u1/settings", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(["Man"], settings.Genders);
        Assert.True(settings.IsDefault);
    }

    [Fact]
    public async Task Profiles_Cards_PostsTheIds_AndReadsEnumsAsStrings()
    {
        var stub = new StubHandler("""[{"profile":{"userId":"u2","displayName":"Ada","birthDate":"1990-01-01","gender":"Woman","city":{"osmId":"R1","name":"Milano","region":null,"countryCode":"IT","latitude":1,"longitude":2},"bio":null,"updatedAt":"2026-12-28T10:00:00+00:00"},"counts":{"wine":1,"beer":0,"amaro":0},"top":[{"userId":"u2","drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","position":1,"score":90}]}]""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });

        var cards = await client.GetCardsAsync(new ProfileCardsDto(["u2"], 3), Ct);

        Assert.Equal("/internal/profiles/cards", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, stub.Last.Method);
        Assert.Equal(DrinkCategory.Wine, cards[0].Top[0].Category);
    }

    [Fact]
    public async Task Chat_Send_EscapesTheUser_AndReadsTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"seq":12,"sentAt":"2026-12-28T10:00:00+00:00","conversation":{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","status":"Permanent","startedBy":"a/b","participants":[{"userId":"a/b","lastReadAt":null},{"userId":"c","lastReadAt":"2026-12-28T09:00:00+00:00"}],"createdAt":"2026-12-27T10:00:00+00:00","expiresAt":null,"lastMessageAt":"2026-12-28T10:00:00+00:00","epoch":3,"unread":0}}""");
        var client = new ChatClient(new HttpClient(stub) { BaseAddress = new Uri("http://chat/") });
        var chat = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var sent = await client.SendAsync("a/b", chat, new SendChatMessageDto(Guid.Empty, "Application", 3, [1, 2], null), Ct);

        Assert.Equal("/internal/chat/users/a%2Fb/conversations/6d6fefc5-cb95-5cce-957b-968bf463f6ab/messages", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Contains("\"data\":\"AQI=\"", stub.LastBody, StringComparison.Ordinal);
        Assert.Equal(12, sent.Seq);
        Assert.Equal(("Permanent", 3L, "c"), (sent.Conversation.Status, sent.Conversation.Epoch, sent.Conversation.Participants[1].UserId));
    }

    [Fact]
    public async Task Chat_Messages_PassAfterSeqAndLimit_AndReadTheBytes()
    {
        var stub = new StubHandler("""{"items":[{"seq":5,"kind":"Commit","senderUserId":"u2","senderDeviceId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","epoch":1,"data":"CQg=","sentAt":"2026-12-28T10:00:00+00:00"}],"hasMore":true}""");
        var client = new ChatClient(new HttpClient(stub) { BaseAddress = new Uri("http://chat/") });

        var list = await client.ListMessagesAsync("u1", Guid.Empty, 4, 50, Ct);

        Assert.Equal("?afterSeq=4&limit=50", stub.Last!.RequestUri!.Query);
        Assert.Equal([9, 8], list.Items[0].Data);
        Assert.True(list.HasMore);
    }

    [Fact]
    public async Task Chat_EpochConflict_BecomesTheSameCode()
    {
        var stub = new StubHandler("""{"title":"Conflict","status":409,"code":"CHAT_EPOCH_CONFLICT","traceId":"x"}""", HttpStatusCode.Conflict, "application/problem+json");
        var client = new ChatClient(new HttpClient(stub) { BaseAddress = new Uri("http://chat/") });

        var error = await Assert.ThrowsAsync<WineMatchException>(() => client.SendAsync("u1", Guid.Empty, new SendChatMessageDto(Guid.Empty, "Commit", 0, [1], null), Ct));

        Assert.Equal((ErrorCodes.ChatEpochConflict, 409), (error.Code, error.StatusCode));
    }

    [Fact]
    public async Task Notifications_Preferences_ReadTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"language":"de","hasEmail":true,"pushSubscriptions":2,"items":[{"type":"ChatStarted","inApp":true,"push":true,"email":false}]}""");
        var client = new NotificationsClient(new HttpClient(stub) { BaseAddress = new Uri("http://notifications/") });

        var preferences = await client.GetPreferencesAsync("a b", Ct);

        Assert.Equal("/internal/notifications/users/a%20b/preferences", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(("de", 2, "ChatStarted", true), (preferences.Language, preferences.PushSubscriptions, preferences.Items[0].Type, preferences.Items[0].Push));
    }

    [Fact]
    public async Task Notifications_Unsubscribe_PostsToRemove()
    {
        var stub = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var client = new NotificationsClient(new HttpClient(stub) { BaseAddress = new Uri("http://notifications/") });

        await client.UnsubscribeAsync("u1", new PushUnsubscribeDto("https://push.example.com/x"), Ct);

        Assert.Equal("/internal/notifications/users/u1/push-subscriptions/remove", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Post, stub.Last.Method);
    }

    private sealed class StubHandler(string body, HttpStatusCode status = HttpStatusCode.OK, string mediaType = "application/json") : HttpMessageHandler
    {
        public HttpRequestMessage? Last { get; private set; }

        public int Calls { get; private set; }

        public string LastBody { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Last = request;
            Calls++;
            LastBody = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return await Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, mediaType) });
        }
    }
}
