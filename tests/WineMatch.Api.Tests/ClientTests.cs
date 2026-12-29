using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using WineMatch.Api.Clients;
using WineMatch.Api.Clients.IMPL;
using WineMatch.Api.Models.Catalog;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Social;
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
        var stub = new StubHandler("""{"items":[{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","name":"Único","producer":"Vega Sicilia","style":null,"country":"ES","region":null,"abv":null,"status":"Approved","listed":true,"source":"Seed","proposedBy":null,"imageId":null,"imageCredit":null,"imageLicense":null,"imagePage":null}],"page":1,"pageSize":20,"total":1}""");
        var client = new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });

        var page = await client.SearchAsync("ca' del bosco & co", DrinkCategory.Wine, 2, null, Ct);

        Assert.Equal("/internal/drinks?q=ca%27%20del%20bosco%20%26%20co&category=Wine&page=2", stub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(DrinkCategory.Wine, page.Items[0].Category);
        Assert.True(page.Items[0].Listed);
    }

    [Fact]
    public async Task SearchByName_AndUntag_EscapeTheirValues()
    {
        var people = new StubHandler("""[{"userId":"u2","displayName":"Anna & Co","cityName":"Milano"}]""");
        var untag = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var postId = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var found = await new ProfilesClient(new HttpClient(people) { BaseAddress = new Uri("http://profiles/") }).SearchAsync("u/1", "anna & co", Ct);
        await new SocialClient(new HttpClient(untag) { BaseAddress = new Uri("http://social/") }).UntagAsync(postId, "u/1", Ct);

        Assert.Equal("/internal/profiles/users/u%2F1/search?q=anna%20%26%20co", people.Last!.RequestUri!.PathAndQuery);
        Assert.Equal("Milano", Assert.Single(found).CityName);
        Assert.Equal("/internal/social/posts/6d6fefc5-cb95-5cce-957b-968bf463f6ab/tags/u%2F1", untag.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(HttpMethod.Delete, untag.Last.Method);
    }

    [Fact]
    public async Task Catalog_LabelImages_UseTheInternalPaths()
    {
        var drinkId = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");
        var imageId = Guid.Parse("01950000-0000-7000-8000-000000000001");
        var pending = new StubHandler("""{"items":[{"drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","sourceUrl":"https://images.openfoodfacts.org/1.jpg","attempts":2}]}""");
        var set = new StubHandler("""{"previousImageId":"01950000-0000-7000-8000-000000000001"}""");
        var failure = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var origin = new StubHandler("""{"items":[],"page":1,"pageSize":20,"total":0}""");

        var tasks = await new CatalogClient(new HttpClient(pending) { BaseAddress = new Uri("http://catalog/") }).ListPendingLabelImagesAsync(50, Ct);
        var change = await new CatalogClient(new HttpClient(set) { BaseAddress = new Uri("http://catalog/") }).SetLabelImageAsync(drinkId, new CatalogSetLabelImageRequest(imageId, true), Ct);
        await new CatalogClient(new HttpClient(failure) { BaseAddress = new Uri("http://catalog/") }).RecordLabelImageFailureAsync(drinkId, Ct);
        await new CatalogClient(new HttpClient(origin) { BaseAddress = new Uri("http://catalog/") }).ListPendingAsync("Import", null, 50, Ct);

        Assert.Equal("/internal/drinks/label-images/pending?limit=50", pending.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(2, Assert.Single(tasks.Items).Attempts);
        Assert.Equal(HttpMethod.Put, set.Last!.Method);
        Assert.Equal($"/internal/drinks/{drinkId:D}/label-image", set.Last.RequestUri!.PathAndQuery);
        Assert.Contains("\"fromUser\":true", set.LastBody, StringComparison.Ordinal);
        Assert.Equal(imageId, change.PreviousImageId);
        Assert.Equal(HttpMethod.Post, failure.Last!.Method);
        Assert.Equal($"/internal/drinks/{drinkId:D}/label-image/failures", failure.Last.RequestUri!.PathAndQuery);
        Assert.Equal("/internal/drinks/pending?origin=Import&pageSize=50", origin.Last!.RequestUri!.PathAndQuery);

        var requeue = new StubHandler("""{"count":7}""");
        var requeued = await new CatalogClient(new HttpClient(requeue) { BaseAddress = new Uri("http://catalog/") }).RequeueFailedLabelImagesAsync(Ct);
        Assert.Equal(HttpMethod.Post, requeue.Last!.Method);
        Assert.Equal("/internal/drinks/label-images/failed/requeue", requeue.Last.RequestUri!.PathAndQuery);
        Assert.Equal(7, requeued.Count);
    }

    [Fact]
    public async Task Catalog_CorrectionAndSourceRemoval_UseTheInternalPaths()
    {
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");
        var correct = new StubHandler("""{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Beer","name":"Peroni","producer":null,"style":null,"country":null,"region":null,"abv":null,"status":"Pending"}""");
        var stop = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var list = new StubHandler("""{"items":[{"drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","imageId":"01950000-0000-7000-8000-000000000001"}]}""");
        var clear = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var delete = new StubHandler("""{"deleted":3,"kept":1}""");

        var drink = await NewCatalog(correct).CorrectAsync(id, new CatalogCorrectRequest(DrinkCategory.Beer, "Peroni", null, null), Ct);
        await NewCatalog(stop).StopSourceAsync("Wikidata", Ct);
        var images = await NewCatalog(list).ListSourceImagesAsync("Wikidata", 200, Ct);
        await NewCatalog(clear).ClearSourceImagesAsync("Wikidata", new CatalogClearSourceImagesRequest([images.Items[0].ImageId]), Ct);
        var removal = await NewCatalog(delete).DeleteUnusedDrinksAsync("Wikidata", Ct);

        Assert.Equal((HttpMethod.Put, $"/internal/drinks/{id:D}"), (correct.Last!.Method, correct.Last.RequestUri!.PathAndQuery));
        Assert.Contains("\"category\":\"Beer\"", correct.LastBody, StringComparison.Ordinal);
        Assert.Equal("Peroni", drink.Name);
        Assert.Equal((HttpMethod.Post, "/internal/drink-sources/Wikidata/stop"), (stop.Last!.Method, stop.Last.RequestUri!.PathAndQuery));
        Assert.Equal("/internal/drink-sources/Wikidata/images?limit=200", list.Last!.RequestUri!.PathAndQuery);
        Assert.Equal("/internal/drink-sources/Wikidata/images/cleared", clear.Last!.RequestUri!.PathAndQuery);
        Assert.Contains("\"imageIds\":[\"01950000-0000-7000-8000-000000000001\"]", clear.LastBody, StringComparison.Ordinal);
        Assert.Equal((HttpMethod.Delete, "/internal/drink-sources/Wikidata/drinks"), (delete.Last!.Method, delete.Last.RequestUri!.PathAndQuery));
        Assert.Equal(new CatalogSourceRemoval(3, 1), removal);
    }

    private static CatalogClient NewCatalog(StubHandler stub)
    {
        return new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });
    }

    [Fact]
    public async Task Catalog_LabelMatches_PostsTheText_AndReadsTheMatches()
    {
        var stub = new StubHandler("""{"items":[{"drink":{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","category":"Wine","name":"Único","producer":"Vega Sicilia","style":null,"country":"ES","region":null,"abv":null,"status":"Approved"},"score":88}],"vintage":2012,"abv":14.5}""");
        var client = new CatalogClient(new HttpClient(stub) { BaseAddress = new Uri("http://catalog/") });

        var result = await client.MatchLabelAsync(new CatalogLabelMatchRequest("VEGA SICILIA UNICO 2012", DrinkCategory.Wine), Ct);

        Assert.Equal(HttpMethod.Post, stub.Last!.Method);
        Assert.Equal("/internal/drinks/label-matches", stub.Last.RequestUri!.PathAndQuery);
        Assert.Equal((88, "Único", 2012, 14.5m), (result.Items[0].Score, result.Items[0].Drink.Name, result.Vintage, result.Abv));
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
    public async Task Profiles_AgeDeclaration_PutsTheBody_AndReadsTheDeclarationAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"userId":"a/b","birthDate":"1990-03-04","declaredAt":"2026-12-29T20:00:00+00:00"}""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });

        var declaration = await client.DeclareAgeAsync("a/b", new DeclareAgeDto(new DateOnly(1990, 3, 4), true), Ct);

        Assert.Equal("/internal/profiles/users/a%2Fb/age-declaration", stub.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(HttpMethod.Put, stub.Last.Method);
        Assert.Contains("\"birthDate\":\"1990-03-04\"", stub.LastBody, StringComparison.Ordinal);
        Assert.Equal(new DateOnly(1990, 3, 4), declaration.BirthDate);
    }

    [Fact]
    public async Task Profiles_SuspensionsAndPhotoOwner_UseTheInternalPaths()
    {
        var suspend = new StubHandler(string.Empty, HttpStatusCode.NoContent);
        var lookup = new StubHandler("""{"userIds":["a/b"]}""");
        var owner = new StubHandler("""{"photoId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","userId":"a/b"}""");
        var http = new Uri("http://profiles/");
        var photoId = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        await new ProfilesClient(new HttpClient(suspend) { BaseAddress = http }).SuspendAsync("a/b", new SuspendDto("admin"), Ct);
        Assert.Equal((HttpMethod.Put, "/internal/suspensions/users/a%2Fb"), (suspend.Last!.Method, suspend.Last.RequestUri!.AbsolutePath));
        Assert.Contains("\"suspendedBy\":\"admin\"", suspend.LastBody, StringComparison.Ordinal);
        await new ProfilesClient(new HttpClient(suspend) { BaseAddress = http }).ReactivateAsync("a/b", Ct);
        Assert.Equal((HttpMethod.Delete, "/internal/suspensions/users/a%2Fb"), (suspend.Last.Method, suspend.Last.RequestUri!.AbsolutePath));
        var suspended = await new ProfilesClient(new HttpClient(lookup) { BaseAddress = http }).LookupSuspendedAsync(new SuspensionLookupDto(["a/b", "c"]), Ct);
        Assert.Equal((HttpMethod.Post, "/internal/suspensions/lookup"), (lookup.Last!.Method, lookup.Last.RequestUri!.AbsolutePath));
        Assert.Equal(["a/b"], suspended.UserIds);
        var photo = await new ProfilesClient(new HttpClient(owner) { BaseAddress = http }).GetPhotoOwnerAsync(photoId, Ct);
        Assert.Equal("/internal/photo-owners/6d6fefc5-cb95-5cce-957b-968bf463f6ab", owner.Last!.RequestUri!.AbsolutePath);
        Assert.Equal(new ProfilePhotoOwnerDto(photoId, "a/b"), photo);
    }

    [Fact]
    public async Task Chat_Preferences_AreReadAndSavedPerUser()
    {
        var stub = new StubHandler("""{"readReceipts":false,"typingIndicators":true}""");
        var client = new ChatClient(new HttpClient(stub) { BaseAddress = new Uri("http://chat/") });

        var read = await client.GetPreferencesAsync("a/b", Ct);
        Assert.Equal((HttpMethod.Get, "/internal/chat/users/a%2Fb/preferences"), (stub.Last!.Method, stub.Last.RequestUri!.AbsolutePath));
        var saved = await client.SavePreferencesAsync("a/b", new SaveChatPreferencesDto(false, true), Ct);

        Assert.Equal((HttpMethod.Put, "/internal/chat/users/a%2Fb/preferences"), (stub.Last.Method, stub.Last.RequestUri!.AbsolutePath));
        Assert.Contains("\"readReceipts\":false", stub.LastBody, StringComparison.Ordinal);
        Assert.Equal((new ChatPreferencesDto(false, true), new ChatPreferencesDto(false, true)), (read, saved));
    }

    [Fact]
    public async Task OneComment_IsReadWithItsParentAndTheViewer()
    {
        var parent = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");
        var id = Guid.Parse("7d6fefc5-cb95-5cce-957b-968bf463f6ab");
        var social = new StubHandler("""{"id":"7d6fefc5-cb95-5cce-957b-968bf463f6ab","postId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","authorId":"u1","text":"Ciao","createdAt":"2026-12-29T20:00:00+00:00"}""");
        var events = new StubHandler("""{"id":"7d6fefc5-cb95-5cce-957b-968bf463f6ab","eventId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","authorId":"u1","text":"Ciao","createdAt":"2026-12-29T20:00:00+00:00"}""");

        var onPost = await new SocialClient(new HttpClient(social) { BaseAddress = new Uri("http://social/") }).GetCommentAsync(parent, id, "a/b", Ct);
        var onEvent = await new EventsClient(new HttpClient(events) { BaseAddress = new Uri("http://events/") }).GetCommentAsync(parent, id, "a/b", Ct);

        Assert.Equal($"/internal/social/posts/{parent}/comments/{id}?viewerId=a%2Fb", social.Last!.RequestUri!.PathAndQuery);
        Assert.Equal($"/internal/events/events/{parent}/comments/{id}?viewerId=a%2Fb", events.Last!.RequestUri!.PathAndQuery);
        Assert.Equal((parent, "u1", "Ciao"), (onPost.PostId, onPost.AuthorId, onPost.Text));
        Assert.Equal((parent, "u1", "Ciao"), (onEvent.EventId, onEvent.AuthorId, onEvent.Text));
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

    [Fact]
    public async Task Social_Feed_PassesTheCursor_AndReadsTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"items":[{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","authorId":"a/b","drinkId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","drinkCategory":"Beer","drinkName":"IPA","drinkProducer":null,"vintage":null,"score":80,"text":null,"place":{"id":"N1","name":"Pub","city":null,"countryCode":"IT","latitude":45.1,"longitude":9.2},"taggedUserIds":["c"],"photoWidth":10,"photoHeight":20,"likeCount":2,"commentCount":1,"likedByViewer":true,"createdAt":"2026-12-01T09:00:00+00:00"}],"next":{"at":"2026-12-01T09:00:00+00:00","id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab"}}""");
        var client = new SocialClient(new HttpClient(stub) { BaseAddress = new Uri("http://social/") });
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var page = await client.FeedAsync("a/b", new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.FromHours(1)), id, 5, Ct);

        Assert.Equal("/internal/social/users/a%2Fb/feed?beforeAt=2026-12-01T09%3A00%3A00.0000000%2B00%3A00&beforeId=6d6fefc5-cb95-5cce-957b-968bf463f6ab&limit=5", stub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(DrinkCategory.Beer, page.Items[0].DrinkCategory);
        Assert.Equal("N1", page.Items[0].Place!.Id);
        Assert.Equal(id, page.Next!.Id);
    }

    [Fact]
    public async Task Social_Like_UsesPut_AndComment_EscapesTheUser()
    {
        var stub = new StubHandler("""{"liked":true,"likeCount":3}""");
        var client = new SocialClient(new HttpClient(stub) { BaseAddress = new Uri("http://social/") });
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var like = await client.LikeAsync(id, "a b", Ct);

        Assert.Equal(HttpMethod.Put, stub.Last!.Method);
        Assert.Equal("/internal/social/posts/6d6fefc5-cb95-5cce-957b-968bf463f6ab/likes/a%20b", stub.Last.RequestUri!.AbsolutePath);
        Assert.Equal(new PostLikeStateDto(true, 3), like);
    }

    [Fact]
    public async Task Profiles_Follow_UsesPut_AndRelation_EscapesBothIds()
    {
        var stub = new StubHandler("""{"outgoing":"Pending","incoming":"None","canSeePrivate":false}""");
        var client = new ProfilesClient(new HttpClient(stub) { BaseAddress = new Uri("http://profiles/") });

        var followed = await client.FollowAsync("a/b", "c d", Ct);
        Assert.Equal(HttpMethod.Put, stub.Last!.Method);
        Assert.Equal("/internal/follows/users/a%2Fb/following/c%20d", stub.Last.RequestUri!.AbsolutePath);
        var relation = await client.GetRelationAsync("a&b", "c", Ct);

        Assert.Equal("/internal/follows/relation?viewerId=a%26b&ownerId=c", stub.Last.RequestUri!.PathAndQuery);
        Assert.Equal(new RelationDto("Pending", "None", false), followed);
        Assert.Equal(followed, relation);
    }

    [Fact]
    public async Task Photon_Venues_FilterTheKinds_AndPassThePosition()
    {
        var stub = new StubHandler("""{"features":[{"geometry":{"coordinates":[9.19,45.46]},"properties":{"osm_type":"N","osm_id":42,"name":"Enoteca","city":"Milano","countrycode":"IT","osm_key":"shop","osm_value":"wine"}}]}""");
        var client = new PhotonPlaceSearchClient(new HttpClient(stub) { BaseAddress = new Uri("https://photon.test/") }, new MemoryCache(new MemoryCacheOptions()), Microsoft.Extensions.Options.Options.Create(new PlaceSearchOptions()));

        var venues = await client.SearchVenuesAsync("enoteca", "it", 45.4, 9.1, Ct);

        Assert.Contains("osm_tag=shop:wine", stub.Last!.RequestUri!.Query, StringComparison.Ordinal);
        Assert.Contains("&lat=45.4&lon=9.1", stub.Last.RequestUri.Query, StringComparison.Ordinal);
        Assert.Equal(("N42", "Enoteca", "Milano", "IT", "wine"), (venues[0].OsmId, venues[0].Name, venues[0].City, venues[0].CountryCode, venues[0].Kind));
    }

    [Fact]
    public async Task Photon_Venues_AreCached_ForTheSameTextAroundTheSamePlace()
    {
        var stub = new StubHandler("""{"features":[]}""");
        var client = new PhotonPlaceSearchClient(new HttpClient(stub) { BaseAddress = new Uri("https://photon.test/") }, new MemoryCache(new MemoryCacheOptions()), Microsoft.Extensions.Options.Options.Create(new PlaceSearchOptions()));

        await client.SearchVenuesAsync("Enoteca", "it", 45.4641, 9.1896, Ct);
        await client.SearchVenuesAsync(" enoteca ", "it", 45.4602, 9.1911, Ct);
        Assert.Equal(1, stub.Calls);
        Assert.Contains("&lat=45.46&lon=9.19", stub.Last!.RequestUri!.Query, StringComparison.Ordinal);

        await client.SearchVenuesAsync("enoteca", "it", 41.9, 12.5, Ct);
        await client.SearchVenuesAsync("enoteca", "it", null, null, Ct);
        await client.SearchCitiesAsync("enoteca", "it", Ct);
        Assert.Equal(4, stub.Calls);
    }

    [Fact]
    public async Task Events_Get_EscapesTheViewer_AndReadsTheBodyAsTheServiceWritesIt()
    {
        var stub = new StubHandler("""{"id":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","organizerId":"o","title":"Festa","description":null,"startsAt":"2027-03-01T19:00:00+00:00","endsAt":null,"visibility":"Private","city":{"osmId":"R1","name":"Milano","countryCode":"IT"},"place":{"id":"N1","name":"Enoteca","city":"Milano","countryCode":"IT","latitude":45.1,"longitude":9.2},"options":{"answers":true,"guestListVisible":false,"guestsCanInvite":true,"groupChat":false},"sourceUrl":null,"photos":[{"photoId":"6d6fefc5-cb95-5cce-957b-968bf463f6ab","position":0,"width":10,"height":20}],"counts":{"going":1,"maybe":2,"notGoing":3,"invited":4,"comments":5},"viewerAnswer":"Maybe","viewerInvitedBy":"o","viewerCanInvite":true,"viewerCanSeeGuests":false,"createdAt":"2026-12-01T09:00:00+00:00"}""");
        var client = new EventsClient(new HttpClient(stub) { BaseAddress = new Uri("http://events/") });
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var item = await client.GetAsync(id, "a b", Ct);

        Assert.Equal("/internal/events/events/6d6fefc5-cb95-5cce-957b-968bf463f6ab?viewerId=a%20b", stub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(("Private", "R1", "N1", true, "Maybe"), (item.Visibility, item.City.OsmId, item.Place!.Id, item.Options.GuestsCanInvite, item.ViewerAnswer));
        Assert.Equal(new EventCountsDto(1, 2, 3, 4, 5), item.Counts);
        Assert.Equal(new EventPhotoDto(id, 0, 10, 20), item.Photos[0]);
    }

    [Fact]
    public async Task Events_Search_PassesTheFiltersAndTheCursor()
    {
        var stub = new StubHandler("""{"items":[],"next":null}""");
        var client = new EventsClient(new HttpClient(stub) { BaseAddress = new Uri("http://events/") });
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        await client.SearchAsync("v", new EventSearchQuery("IT", "R 1", new DateOnly(2027, 3, 1), null, new DateTimeOffset(2027, 3, 1, 19, 0, 0, TimeSpan.Zero), id, 10), Ct);

        Assert.Equal("/internal/events/events?viewerId=v&countryCode=IT&cityOsmId=R%201&from=2027-03-01&afterAt=2027-03-01T19%3A00%3A00.0000000%2B00%3A00&afterId=6d6fefc5-cb95-5cce-957b-968bf463f6ab&limit=10", stub.Last!.RequestUri!.PathAndQuery);
    }

    [Fact]
    public async Task EventChat_ReadsTheMembers_AndSyncsTheConversation()
    {
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");
        var chatId = Guid.Parse("0f6fefc5-cb95-5cce-957b-968bf463f6ab");
        var membersStub = new StubHandler("""{"organizerId":"host","title":"Festa","open":true,"userIds":["a","b"]}""");
        var chatStub = new StubHandler($$"""{"conversationId":"{{chatId}}","participantIds":["host","a"]}""");
        var closedStub = new StubHandler("""{"conversationId":null,"participantIds":[]}""");

        var members = await new EventsClient(new HttpClient(membersStub) { BaseAddress = new Uri("http://events/") }).ListChatMembersAsync(id, Ct);
        var request = new SyncEventChatDto(members.OrganizerId, members.Title, members.Open, true, members.UserIds);
        var chat = await new ChatClient(new HttpClient(chatStub) { BaseAddress = new Uri("http://chat/") }).SyncEventChatAsync(id, request, Ct);
        var closed = await new ChatClient(new HttpClient(closedStub) { BaseAddress = new Uri("http://chat/") }).SyncEventChatAsync(id, request, Ct);

        Assert.Equal("/internal/events/events/6d6fefc5-cb95-5cce-957b-968bf463f6ab/chat-members", membersStub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal("/internal/chat/events/6d6fefc5-cb95-5cce-957b-968bf463f6ab/conversation", chatStub.Last!.RequestUri!.PathAndQuery);
        Assert.Equal(HttpMethod.Put, chatStub.Last.Method);
        Assert.Contains("\"userIds\":[\"a\",\"b\"]", chatStub.LastBody, StringComparison.Ordinal);
        Assert.Equal((chatId, 2), (chat.ConversationId!.Value, chat.ParticipantIds.Count));
        Assert.Null(closed.ConversationId);
    }

    [Fact]
    public async Task Events_Invite_PostsTheInviter_AndAnswer_UsesPut()
    {
        var stub = new StubHandler("""{"created":true}""");
        var client = new EventsClient(new HttpClient(stub) { BaseAddress = new Uri("http://events/") });
        var id = Guid.Parse("6d6fefc5-cb95-5cce-957b-968bf463f6ab");

        var invited = await client.InviteAsync(id, "a/b", new InviteDto("c", "Forward"), Ct);

        Assert.Equal("/internal/events/events/6d6fefc5-cb95-5cce-957b-968bf463f6ab/invitations?userId=a%2Fb", stub.Last!.RequestUri!.PathAndQuery);
        Assert.Contains("\"source\":\"Forward\"", stub.LastBody, StringComparison.Ordinal);
        Assert.True(invited.Created);
    }

    [Fact]
    public async Task OpenGraph_ReadsTheTags_InEitherAttributeOrder_AndDecodesThem()
    {
        var html = """<html><head><meta content="Festa &amp; vino" property="og:title"><meta property='og:description' content='Sabato'><meta name="og:image" content="https://x.cdninstagram.com/a.jpg"></head></html>""";
        var stub = new StubHandler(html, mediaType: "text/html");
        var client = new OpenGraphClient(new HttpClient(stub), NullLogger<OpenGraphClient>.Instance);

        var page = await client.ReadPageAsync(new Uri("https://www.instagram.com/p/x/"), new HostAllowList(["instagram.com"]), 1024 * 1024, Ct);

        Assert.Equal(new ImportedPage("Festa & vino", "Sabato", "https://x.cdninstagram.com/a.jpg"), page);
    }

    [Fact]
    public async Task OpenGraph_RedirectToAnotherHost_IsNotFollowed()
    {
        var stub = new RedirectHandler(new Uri("http://169.254.169.254/latest/meta-data/"));
        var client = new OpenGraphClient(new HttpClient(stub), NullLogger<OpenGraphClient>.Instance);

        var page = await client.ReadPageAsync(new Uri("https://www.instagram.com/p/x/"), new HostAllowList(["instagram.com"]), 1024 * 1024, Ct);

        Assert.Null(page);
        Assert.Equal(1, stub.Calls);
    }

    [Fact]
    public async Task OpenGraph_PageOverTheLimit_IsNotRead()
    {
        var stub = new StubHandler(new string('x', 5000), mediaType: "text/html");
        var client = new OpenGraphClient(new HttpClient(stub), NullLogger<OpenGraphClient>.Instance);

        var page = await client.ReadPageAsync(new Uri("https://www.instagram.com/p/x/"), new HostAllowList(["instagram.com"]), 1000, Ct);

        Assert.Null(page);
    }

    [Theory]
    [InlineData("8.8.8.8", true)]
    [InlineData("2a03:2880:f12f:83:face:b00c:0:25de", true)]
    [InlineData("127.0.0.1", false)]
    [InlineData("10.42.0.5", false)]
    [InlineData("172.20.1.1", false)]
    [InlineData("192.168.1.1", false)]
    [InlineData("169.254.169.254", false)]
    [InlineData("100.64.0.1", false)]
    [InlineData("0.0.0.0", false)]
    [InlineData("::1", false)]
    [InlineData("fd00::1", false)]
    [InlineData("fe80::1", false)]
    [InlineData("::ffff:10.0.0.1", false)]
    public void PublicAddress_RefusesPrivateRanges(string address, bool expected)
    {
        Assert.Equal(expected, PublicAddressConnector.IsPublic(IPAddress.Parse(address)));
    }

    [Theory]
    [InlineData("https://www.instagram.com/p/x", true)]
    [InlineData("https://instagram.com/p/x", true)]
    [InlineData("http://www.instagram.com/p/x", false)]
    [InlineData("https://www.instagram.com:8443/p/x", false)]
    [InlineData("https://instagram.com.evil.com/p/x", false)]
    [InlineData("https://notinstagram.com/p/x", false)]
    public void HostAllowList_AcceptsOnlyHttpsHostsAndSubdomains(string url, bool expected)
    {
        Assert.Equal(expected, new HostAllowList(["instagram.com"]).Allows(new Uri(url)));
    }

    private sealed class RedirectHandler(Uri location) : HttpMessageHandler
    {
        public int Calls { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Calls++;
            var response = new HttpResponseMessage(HttpStatusCode.Found);
            response.Headers.Location = location;
            return Task.FromResult(response);
        }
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
