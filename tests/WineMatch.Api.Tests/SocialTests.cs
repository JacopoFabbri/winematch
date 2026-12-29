using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.DependencyInjection;
using SkiaSharp;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.Seed;
using WineMatch.Api.Models.V1;
using WineMatch.Api.SubServices.INT;
using WineMatch.ServiceDefaults.Models;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Tests;

/// <summary>Follows, personal photos and posts through the gateway, with the photos reduced and stored for real.</summary>
public sealed class SocialTests
{
    private static readonly JsonSerializerOptions Json = CreateJson();

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task ProfilePhoto_IsReducedAndStored_AndShownOnlyToAcceptedFollowers()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("owner"));
        factory.Profiles.Follow("friend", "owner");

        var uploaded = await ReadAsync<ProfilePhotoResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/profiles/me/photos", "owner", new ByteArrayContent(Png(2000, 1000))));
        var byFriend = await ReadAsync<ProfileResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/profiles/owner", "friend"));
        var byStranger = await ReadAsync<ProfileResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/profiles/owner", "stranger"));
        var fileByFriend = await SendAsync(factory, HttpMethod.Get, uploaded.ThumbUrl, "friend");
        var fileByStranger = await SendAsync(factory, HttpMethod.Get, uploaded.Url, "stranger");

        Assert.Equal((1600, 800), (uploaded.Width, uploaded.Height));
        Assert.True(factory.Files.Files.ContainsKey($"profile-photos/{uploaded.Id:N}/full.webp"));
        Assert.True(factory.Files.Files.ContainsKey($"profile-photos/{uploaded.Id:N}/thumb.webp"));
        Assert.Equal(uploaded.ThumbUrl, byFriend.AvatarUrl);
        Assert.Single(byFriend.Photos!);
        Assert.Equal(new RelationResult("Accepted", "None", true), byFriend.Relation);
        Assert.Equal(1, byFriend.Follows!.Followers);
        Assert.Null(byFriend.Follows.Requests);
        Assert.Null(byStranger.Photos);
        Assert.Null(byStranger.AvatarUrl);
        Assert.Equal(HttpStatusCode.OK, fileByFriend.StatusCode);
        Assert.Equal("image/webp", fileByFriend.Content.Headers.ContentType!.MediaType);
        Assert.Contains("immutable", fileByFriend.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, fileByStranger.StatusCode);
        Assert.Equal("PROFILE_PHOTO_NOT_FOUND", await CodeAsync(fileByStranger));
    }

    [Fact]
    public async Task ProfilePhoto_NotAnImage_IsPhotoInvalid_AndNothingIsStored()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("owner"));

        var response = await SendAsync(factory, HttpMethod.Post, "/api/v1/profiles/me/photos", "owner", new ByteArrayContent(Encoding.UTF8.GetBytes("not an image")));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("PHOTO_INVALID", await CodeAsync(response));
        Assert.Empty(factory.Files.Files);
    }

    [Fact]
    public async Task Post_Multipart_CreatesThePost_StoresThePhoto_AndServesItToFollowers()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("author"));
        factory.Profiles.Follow("friend", "author");
        var request = new CreatePostV1Request(Guid.NewGuid(), 2019, 92, "Grande.", new PostPlaceResult("N42", "Enoteca", "Milano", "IT", 45.4, 9.1), null);

        var created = await ReadAsync<PostResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/posts", "author", Multipart(request, Png(800, 600))));
        var photo = await SendAsync(factory, HttpMethod.Get, created.PhotoUrl, "friend");
        var hidden = await SendAsync(factory, HttpMethod.Get, created.PhotoUrl, "stranger");
        var feed = await ReadAsync<PostPageResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/feed", "friend"));
        var privatePosts = await SendAsync(factory, HttpMethod.Get, "/api/v1/profiles/author/posts", "stranger");

        Assert.Equal("Nome", created.Author.DisplayName);
        Assert.True(created.IsMine);
        Assert.Equal((800, 600), (created.PhotoWidth, created.PhotoHeight));
        Assert.Equal("N42", created.Place!.Id);
        Assert.True(factory.Files.Files.ContainsKey($"post-photos/{created.Id:N}/full.webp"));
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, hidden.StatusCode);
        Assert.Equal(created.Id, Assert.Single(feed.Items).Id);
        Assert.False(feed.Items[0].IsMine);
        Assert.Equal("POSTS_PRIVATE", await CodeAsync(privatePosts));
    }

    [Fact]
    public async Task Untag_TakesTheCallerOffThePost_AndClosesItsPhotoAtOnce()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("author"));
        factory.Profiles.AddProfile(NewProfile("tagged"));
        var created = await ReadAsync<PostResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/posts", "author", Multipart(new CreatePostV1Request(Guid.NewGuid(), null, null, null, null, ["tagged"]), Png(400, 400))));
        var before = await SendAsync(factory, HttpMethod.Get, created.PhotoUrl, "tagged");

        var removed = await SendAsync(factory, HttpMethod.Delete, $"/api/v1/posts/{created.Id}/tags/me", "tagged");
        var after = await SendAsync(factory, HttpMethod.Get, created.PhotoUrl, "tagged");
        var byAuthor = await ReadAsync<PostResult>(await SendAsync(factory, HttpMethod.Get, $"/api/v1/posts/{created.Id}", "author"));

        Assert.Equal(HttpStatusCode.OK, before.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, removed.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, after.StatusCode);
        Assert.Empty(byAuthor.Tagged);
    }

    [Fact]
    public async Task Post_WithoutPhoto_IsValidationFailed_AndRejectedByTheService_DeletesThePhoto()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("author"));
        var noPhoto = new MultipartFormDataContent { { JsonContent.Create(new CreatePostV1Request(Guid.NewGuid(), null, null, null, null, null), options: Json), "post" } };

        var missing = await SendAsync(factory, HttpMethod.Post, "/api/v1/posts", "author", noPhoto);
        var rejected = await SendAsync(factory, HttpMethod.Post, "/api/v1/posts", "author", Multipart(new CreatePostV1Request(Guid.Empty, null, null, null, null, null), Png(100, 100)));

        Assert.Equal("VALIDATION_FAILED", await CodeAsync(missing));
        Assert.Equal("DRINK_NOT_FOUND", await CodeAsync(rejected));
        Assert.Empty(factory.Files.Files);
    }

    [Fact]
    public async Task SearchByName_AnswersNameAndCity_OfTheOthers()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("me-user") with { DisplayName = "Anna Io" });
        factory.Profiles.AddProfile(NewProfile("other") with { DisplayName = "Anna" });

        var found = await ReadAsync<List<ProfileMatchResult>>(await SendAsync(factory, HttpMethod.Get, "/api/v1/profiles/search?q=anna", "me-user"));

        Assert.Equal(new ProfileMatchResult("other", "Anna", "Milano"), Assert.Single(found));
    }

    [Fact]
    public async Task Follow_And_Venues_PassThrough()
    {
        await using var factory = new ApiFactory();

        var self = await SendAsync(factory, HttpMethod.Put, "/api/v1/follows/following/me-user", "me-user");
        var relation = await ReadAsync<RelationResult>(await SendAsync(factory, HttpMethod.Put, "/api/v1/follows/following/other", "me-user"));
        var venues = await ReadAsync<List<VenueResult>>(await SendAsync(factory, HttpMethod.Get, "/api/v1/places/venues?q=enoteca&lat=45.4&lon=9.1", "me-user"));

        Assert.Equal("FOLLOW_SELF", await CodeAsync(self));
        Assert.Equal("Pending", relation.Outgoing);
        Assert.Equal(("N42", "wine"), (venues[0].Id, venues[0].Kind));
    }

    [Fact]
    public async Task TestAccountsSeed_AddsPlaceholderPhotosAndPosts_Once()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("prova"));
        factory.Profiles.AddProfile(NewProfile("prova2"));
        factory.Profiles.Follow("prova", "prova2");
        factory.Profiles.Follow("prova2", "prova");
        foreach (var category in Enum.GetValues<DrinkCategory>())
        {
            factory.Profiles.AddEntry("prova", new TasteEntryDto(Guid.NewGuid(), category, 1, 80, null, []));
            factory.Profiles.AddEntry("prova2", new TasteEntryDto(Guid.NewGuid(), category, 1, 80, null, []));
        }

        var body = JsonContent.Create(new TestAccountsV1Request("prova", "prova2"));
        var first = await ReadAsync<TestAccountsResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/admin/test-accounts", "admin", body, WineMatchRoles.Admin));
        var second = await ReadAsync<TestAccountsResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/admin/test-accounts", "admin", JsonContent.Create(new TestAccountsV1Request("prova", "prova2")), WineMatchRoles.Admin));
        var feed = await ReadAsync<PostPageResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/feed", "prova"));

        Assert.Equal((4, 3), (first.Photos, first.Posts));
        Assert.Equal((0, 0), (second.Photos, second.Posts));
        Assert.Equal(3, feed.Items.Count);
    }

    [Fact]
    public async Task TestAccountsSeed_MovesASampleEventAlreadyOver_AndKeepsWhatTheAccountChanged()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("prova"));
        factory.Profiles.AddProfile(NewProfile("prova2"));
        await SeedEventsAsync(factory);
        var past = DateTimeOffset.UtcNow.AddDays(-3);
        var (over, coming) = (SeedEvent.Prova[0].Id, SeedEvent.Prova2[0].Id);
        factory.Events.Change(over, e => e with { StartsAt = past, EndsAt = past.AddHours(2), Title = "Cambiato" });
        var comingBefore = await factory.Events.GetAsync(coming, "prova2", Ct);

        var result = await SeedEventsAsync(factory);
        var again = await SeedEventsAsync(factory);
        var moved = await factory.Events.GetAsync(over, "prova", Ct);
        var comingAfter = await factory.Events.GetAsync(coming, "prova2", Ct);

        Assert.Equal(new EventSeedResult(0, 1), result);
        Assert.Equal(new EventSeedResult(0, 0), again);
        Assert.Equal(DateTimeOffset.UtcNow.UtcDateTime.Date.AddDays(14), moved.StartsAt.UtcDateTime.Date);
        Assert.Equal(moved.StartsAt.AddHours(2), moved.EndsAt);
        Assert.Equal("Cambiato", moved.Title);
        Assert.Equal(comingBefore.StartsAt, comingAfter.StartsAt);
    }

    private static async Task<EventSeedResult> SeedEventsAsync(ApiFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<ITestAccountEventSeedSubService>().SeedAsync("prova", "prova2", Ct);
    }

    private static MultipartFormDataContent Multipart(CreatePostV1Request post, byte[] photo)
    {
        var image = new ByteArrayContent(photo);
        image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        return new MultipartFormDataContent
        {
            { JsonContent.Create(post, options: Json), "post" },
            { image, "photo", "photo.png" },
        };
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.DarkRed);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, "Nome", new DateOnly(1990, 1, 1), "Woman", new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiFactory factory, HttpMethod method, string path, string userId, HttpContent? content = null, params string[] roles)
    {
        var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("Cookie", factory.SessionCookie(userId, roles));
        request.Headers.Add("X-CSRF", "1");
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<T>(Json, Ct))!;
    }

    private static async Task<string?> CodeAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        return body.TryGetProperty("code", out var code) ? code.GetString() : null;
    }

    private static JsonSerializerOptions CreateJson()
    {
        var options = new JsonSerializerOptions(JsonSerializerDefaults.Web);
        options.Converters.Add(new JsonStringEnumConverter());
        return options;
    }
}
