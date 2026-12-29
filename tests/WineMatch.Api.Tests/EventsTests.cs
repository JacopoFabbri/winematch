using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SkiaSharp;
using WineMatch.Api.Models.Discovery;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Tests;

/// <summary>Events through the gateway: photos stored for real, invitations into chats, the pool and the link import.</summary>
public sealed class EventsTests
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
    public async Task Create_StoresEveryPhoto_AndServesThemToWhoSeesTheEvent()
    {
        await using var factory = new ApiFactory();

        var created = await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Private"), Png(800, 600), Png(600, 600))));
        var photo = await SendAsync(factory, HttpMethod.Get, created.Photos[1].Url, "organizer");
        var byStranger = await SendAsync(factory, HttpMethod.Get, created.Photos[0].Url, "stranger");

        Assert.Equal(2, created.Photos.Count);
        Assert.True(created.IsOrganizer);
        Assert.Equal("organizer", created.Organizer.UserId);
        Assert.Null(created.Organizer.AvatarUrl);
        Assert.True(factory.Files.Files.ContainsKey($"event-photos/{created.Id:N}/{created.Photos[0].Id:N}/full.webp"));
        Assert.Equal(HttpStatusCode.OK, photo.StatusCode);
        Assert.Equal("image/webp", photo.Content.Headers.ContentType!.MediaType);
        Assert.Equal(HttpStatusCode.NotFound, byStranger.StatusCode);
        Assert.Equal("EVENT_NOT_FOUND", await CodeAsync(byStranger));
    }

    [Fact]
    public async Task Create_WithoutPhotos_IsValidationFailed()
    {
        await using var factory = new ApiFactory();
        var content = new MultipartFormDataContent { { JsonContent.Create(NewEvent("Public"), options: Json), "event" } };

        var response = await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", content);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await CodeAsync(response));
        Assert.Contains("photos", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Create_RejectedByEvents_DeletesTheStoredPhotos()
    {
        await using var factory = new ApiFactory();
        factory.Events.FailNextCreate = true;

        var response = await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Public"), Png(800, 600)));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(factory.Files.Files);
    }

    [Fact]
    public async Task Delete_RemovesThePhotoFiles()
    {
        await using var factory = new ApiFactory();
        var created = await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Public"), Png(800, 600))));

        var byOther = await SendAsync(factory, HttpMethod.Delete, $"/api/v1/events/{created.Id}", "other");
        var deleted = await SendAsync(factory, HttpMethod.Delete, $"/api/v1/events/{created.Id}", "organizer");

        Assert.Equal(HttpStatusCode.NotFound, byOther.StatusCode);
        Assert.Equal(HttpStatusCode.NoContent, deleted.StatusCode);
        Assert.Empty(factory.Files.Files);
    }

    [Fact]
    public async Task InviteFromThePool_OpensAChatWithTheEvent_ForwardDoesNot()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("guest"));
        factory.Profiles.AddProfile(NewProfile("friend"));
        var created = await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Private"), Png(400, 400))));

        var pool = await ReadAsync<InviteV1Result>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/events/{created.Id}/invitations", "organizer", JsonContent.Create(new InviteV1Request("guest", "Pool"), options: Json)));
        var forward = await ReadAsync<InviteV1Result>(await SendAsync(factory, HttpMethod.Post, $"/api/v1/events/{created.Id}/invitations", "organizer", JsonContent.Create(new InviteV1Request("friend", "Forward"), options: Json)));
        var chat = await ReadAsync<ChatDetailResult>(await SendAsync(factory, HttpMethod.Get, $"/api/v1/chats/{pool.ChatId}", "guest"));
        var received = await ReadAsync<InvitationPageResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/events/invitations", "friend"));
        var byGuest = await SendAsync(factory, HttpMethod.Post, $"/api/v1/events/{created.Id}/invitations", "guest", JsonContent.Create(new InviteV1Request("friend", "Forward"), options: Json));

        Assert.True(pool.Created);
        Assert.NotNull(pool.ChatId);
        Assert.Null(forward.ChatId);
        Assert.Equal(created.Id, Assert.Single(chat.Events).EventId);
        Assert.Equal(created.Id, Assert.Single(received.Items).Event.Id);
        Assert.Equal("organizer", received.Items[0].InvitedBy.UserId);
        Assert.Equal(HttpStatusCode.Forbidden, byGuest.StatusCode);
        Assert.Equal("EVENT_INVITE_FORBIDDEN", await CodeAsync(byGuest));
    }

    [Fact]
    public async Task Invite_UnknownUser_IsProfileNotFound_AndNothingIsInvited()
    {
        await using var factory = new ApiFactory();
        var created = await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Public"), Png(400, 400))));

        var response = await SendAsync(factory, HttpMethod.Post, $"/api/v1/events/{created.Id}/invitations", "organizer", JsonContent.Create(new InviteV1Request("nobody", "Pool"), options: Json));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("PROFILE_NOT_FOUND", await CodeAsync(response));
        Assert.Empty(factory.Events.Invitations);
    }

    [Fact]
    public async Task Pool_MixesInAPublicEvent_AndMarkSeen_GoesToBothServices()
    {
        await using var factory = new ApiFactory();
        factory.Profiles.AddProfile(NewProfile("match"));
        factory.Discovery.SetPool("viewer", new PoolPickDto("match", 80, "Similar"));
        var created = await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Public"), Png(400, 400))));
        await ReadAsync<EventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events", "organizer", Multipart(NewEvent("Private"), Png(400, 400))));

        var page = await ReadAsync<PoolPageResult>(await SendAsync(factory, HttpMethod.Get, "/api/v1/pool", "viewer"));
        var seen = await SendAsync(factory, HttpMethod.Post, "/api/v1/pool/seen", "viewer", JsonContent.Create(new MarkSeenV1Request(["match"], [created.Id]), options: Json));

        Assert.Equal(2, page.Items.Count);
        var card = Assert.Single(page.Items, c => c.Kind == "Event");
        Assert.Equal(created.Id, card.Event!.Id);
        Assert.Null(card.Profile);
        Assert.Equal(HttpStatusCode.NoContent, seen.StatusCode);
        Assert.True(factory.Discovery.WasSeen("viewer", "match"));
        Assert.True(factory.Events.WasSeenInPool("viewer", created.Id));
    }

    [Fact]
    public async Task Import_ReadsThePreview_AndRefusesOtherSites()
    {
        await using var factory = new ApiFactory();
        factory.OpenGraph.AddPage("https://www.instagram.com/p/abc/", new ImportedPage("Festa del vino", "Sabato in piazza", "https://scontent.cdninstagram.com/x.jpg"));
        factory.OpenGraph.AddImage("https://scontent.cdninstagram.com/x.jpg", new DownloadedImage([1, 2, 3], "image/jpeg"));

        var imported = await ReadAsync<ImportedEventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events/import", "user", JsonContent.Create(new ImportEventV1Request("https://www.instagram.com/p/abc/"), options: Json)));
        var unreadable = await ReadAsync<ImportedEventResult>(await SendAsync(factory, HttpMethod.Post, "/api/v1/events/import", "user", JsonContent.Create(new ImportEventV1Request("https://www.facebook.com/events/1"), options: Json)));
        var other = await SendAsync(factory, HttpMethod.Post, "/api/v1/events/import", "user", JsonContent.Create(new ImportEventV1Request("https://evil.example.com/instagram.com"), options: Json));
        var http = await SendAsync(factory, HttpMethod.Post, "/api/v1/events/import", "user", JsonContent.Create(new ImportEventV1Request("http://www.instagram.com/p/abc/"), options: Json));

        Assert.True(imported.Found);
        Assert.Equal(("Festa del vino", "Sabato in piazza", "data:image/jpeg;base64,AQID"), (imported.Title, imported.Description, imported.ImageDataUrl));
        Assert.False(unreadable.Found);
        Assert.Equal(HttpStatusCode.BadRequest, other.StatusCode);
        Assert.Equal("EVENT_IMPORT_HOST_NOT_ALLOWED", await CodeAsync(other));
        Assert.Equal("VALIDATION_FAILED", await CodeAsync(http));
    }

    private static SaveEventV1Request NewEvent(string visibility)
    {
        var start = new DateTimeOffset(2027, 3, 1, 19, 0, 0, TimeSpan.Zero);
        return new SaveEventV1Request("Degustazione", "Sei rossi alla cieca.", start, start.AddHours(3), visibility, new EventCityV1("R44915", "Milano", "IT"), null, new EventOptionsV1(true, false, false, false), null);
    }

    private static MultipartFormDataContent Multipart(SaveEventV1Request item, params byte[][] photos)
    {
        var content = new MultipartFormDataContent { { JsonContent.Create(item, options: Json), "event" } };
        foreach (var photo in photos)
        {
            var image = new ByteArrayContent(photo);
            image.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            content.Add(image, "photo", "photo.png");
        }

        return content;
    }

    private static byte[] Png(int width, int height)
    {
        using var bitmap = new SKBitmap(width, height);
        bitmap.Erase(SKColors.DarkGoldenrod);
        using var data = bitmap.Encode(SKEncodedImageFormat.Png, 100);
        return data.ToArray();
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, "Nome", new DateOnly(1990, 1, 1), "Woman", new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private static async Task<HttpResponseMessage> SendAsync(ApiFactory factory, HttpMethod method, string path, string userId, HttpContent? content = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = content };
        request.Headers.Add("Cookie", factory.SessionCookie(userId));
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
