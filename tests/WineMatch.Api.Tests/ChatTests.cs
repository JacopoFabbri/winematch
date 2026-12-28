using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WineMatch.Api.Models.Chat;
using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Contracts;

namespace WineMatch.Api.Tests;

public sealed class ChatTests(ApiFactory factory) : IClassFixture<ApiFactory>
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
    public async Task StartChat_ShowsBothNames_InTheDetailAndTheList()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        factory.Profiles.AddProfile(NewProfile(anna, "Anna"));
        factory.Profiles.AddProfile(NewProfile(bruno, "Bruno"));

        var detail = await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Post, "/api/v1/chats", anna, new StartChatV1Request(bruno)));
        var list = await ReadAsync<ChatPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/chats", bruno));

        Assert.Equal(["Anna", "Bruno"], detail.Chat.Participants.Select(p => p.DisplayName));
        Assert.Equal(detail.Chat.Id, Assert.Single(list.Items).Id);
        Assert.Equal("Temporary", detail.Chat.Status);
    }

    [Fact]
    public async Task ChatOfOthers_IsNotFound_AndEpochConflictKeepsItsCode()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);

        var others = await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chat}", NewUser());
        var conflict = await SendAsync(HttpMethod.Post, $"/api/v1/chats/{chat}/messages", anna, new SendChatMessageV1Request(Guid.NewGuid(), "Application", 7, [1], null));

        Assert.Equal(HttpStatusCode.NotFound, others.StatusCode);
        Assert.Contains("CONVERSATION_NOT_FOUND", await others.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.Conflict, conflict.StatusCode);
        Assert.Contains("CHAT_EPOCH_CONFLICT", await conflict.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task Message_RoundTripsTheCiphertext()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);
        var device = Guid.NewGuid();

        var sent = await ReadAsync<SentChatMessageResult>(await SendAsync(HttpMethod.Post, $"/api/v1/chats/{chat}/messages", anna, new SendChatMessageV1Request(device, "Application", 0, [9, 8, 7], null)));
        var list = await ReadAsync<ChatMessageListResult>(await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chat}/messages?afterSeq=0", bruno));

        var message = Assert.Single(list.Items);
        Assert.Equal(sent.Seq, message.Seq);
        Assert.Equal([9, 8, 7], message.Data);
        Assert.Equal(device, message.SenderDeviceId);
    }

    [Fact]
    public async Task File_IsStoredUnderAServerKey_AndServedImmutable_ToTheParticipantsOnly()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);
        byte[] bytes = [1, 2, 3, 4, 5];

        var file = await ReadAsync<ChatFileResult>(await UploadAsync(chat, anna, new ByteArrayContent(bytes)));
        var download = await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chat}/files/{file.FileId}", bruno);
        var stranger = await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chat}/files/{file.FileId}", NewUser());

        Assert.Equal(5, file.Size);
        Assert.True(factory.Files.Files.ContainsKey(ChatFileLimits.StorageKeyOf(chat, file.FileId)));
        Assert.Equal(bytes, await download.Content.ReadAsByteArrayAsync(Ct));
        Assert.Equal("application/octet-stream", download.Content.Headers.ContentType!.MediaType);
        Assert.Contains("immutable", download.Headers.CacheControl!.ToString(), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.NotFound, stranger.StatusCode);
    }

    [Fact]
    public async Task File_TooLarge_IsRefused_DeclaredOrNot_AndNothingStays()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);
        var big = new byte[ChatFileLimits.MaxBytes + 1];

        var declared = await UploadAsync(chat, anna, new ByteArrayContent(big));
        var streamed = await UploadAsync(chat, anna, new StreamContent(new UnknownLengthStream(big)));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, declared.StatusCode);
        Assert.Contains("CHAT_FILE_TOO_LARGE", await declared.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, streamed.StatusCode);
        Assert.DoesNotContain(factory.Files.Files.Keys, IsKeyOf(chat));
    }

    [Fact]
    public async Task File_WhoseRegistrationFails_IsDeleted_AndTheCodeKept()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);
        factory.Chat.FailFileRegistration = true;
        try
        {
            var response = await UploadAsync(chat, anna, new ByteArrayContent([1, 2, 3]));

            Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
            Assert.Contains("SERVICE_UNAVAILABLE", await response.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
            Assert.DoesNotContain(factory.Files.Files.Keys, IsKeyOf(chat));
        }
        finally
        {
            factory.Chat.FailFileRegistration = false;
        }
    }

    [Fact]
    public async Task File_ForAChatOfOthers_IsNotStored()
    {
        var chat = await StartAsync(NewUser(), NewUser());

        var response = await UploadAsync(chat, NewUser(), new ByteArrayContent([1]));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain(factory.Files.Files.Keys, IsKeyOf(chat));
    }

    [Fact]
    public async Task Notifications_HaveTheActorName_AndPreferencesUseTheSessionEmail()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        factory.Profiles.AddProfile(NewProfile(bruno, "Bruno"));
        factory.Notifications.Add(anna, new NotificationDto(Guid.NewGuid(), "LikeReceived", bruno, null, null, DateTimeOffset.UtcNow, null));
        factory.Notifications.Add(anna, new NotificationDto(Guid.NewGuid(), "LikeReceived", "deleted-user", null, null, DateTimeOffset.UtcNow, null));

        var page = await ReadAsync<NotificationPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/notifications", anna));
        var saved = await ReadAsync<NotificationPreferencesResult>(await SendAsync(HttpMethod.Put, "/api/v1/notifications/preferences", anna, new SaveNotificationPreferencesV1Request("fr", [new NotificationChannelsV1Request("LikeReceived", true, false, true)])));

        Assert.Equal(["Bruno", null], page.Items.Select(n => n.ActorName));
        Assert.Equal(anna + "@example.test", factory.Notifications.SavedFor(anna)!.Email);
        Assert.Equal("fr", saved.Language);
        Assert.True(saved.HasEmail);
    }

    [Fact]
    public async Task LiveStream_StartsReady_ThenDeliversTheParticipantsEvents_NotTheirOwnTyping()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = Guid.NewGuid();
        using var stream = await OpenStreamAsync(bruno);
        Assert.Equal("ready", await NextEventAsync(stream));

        Publish(live => live.Typing(new ChatTyping(chat, bruno, [anna, bruno], DateTimeOffset.UtcNow)));
        Publish(live => live.Typing(new ChatTyping(chat, anna, [anna, bruno], DateTimeOffset.UtcNow.AddMinutes(-5))));
        Publish(live => live.MessageSent(new ChatMessageSent(chat, 3, "Application", anna, [anna, bruno], DateTimeOffset.UtcNow)));

        Assert.Equal("message", await NextEventAsync(stream));
    }

    [Fact]
    public async Task LiveStream_TooManyPages_Is429()
    {
        var user = NewUser();
        using var first = await OpenStreamAsync(user);
        using var second = await OpenStreamAsync(user);

        var third = await SendAsync(HttpMethod.Get, "/api/v1/events", user);

        Assert.Equal(HttpStatusCode.TooManyRequests, third.StatusCode);
        Assert.Contains("RATE_LIMITED", await third.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemovedChat_DeletesItsFiles()
    {
        var (anna, bruno) = (NewUser(), NewUser());
        var chat = await StartAsync(anna, bruno);
        var file = await ReadAsync<ChatFileResult>(await UploadAsync(chat, anna, new ByteArrayContent([1, 2])));
        var key = ChatFileLimits.StorageKeyOf(chat, file.FileId);

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<ILiveEventService>().ChatRemovedAsync(new ChatRemoved(chat, [anna, bruno], [key], DateTimeOffset.UtcNow), Ct);
        }

        Assert.False(factory.Files.Files.ContainsKey(key));
    }

    private void Publish(Action<ILiveEventService> action)
    {
        using var scope = factory.Services.CreateScope();
        action(scope.ServiceProvider.GetRequiredService<ILiveEventService>());
    }

    private async Task<StreamReader> OpenStreamAsync(string userId)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/api/v1/events");
        request.Headers.Add("Cookie", factory.SessionCookie(userId));
        var response = await factory.CreateNoRedirectClient().SendAsync(request, HttpCompletionOption.ResponseHeadersRead, Ct);
        response.EnsureSuccessStatusCode();
        Assert.Equal("text/event-stream", response.Content.Headers.ContentType!.MediaType);
        return new StreamReader(await response.Content.ReadAsStreamAsync(Ct));
    }

    /// <summary>The next event type that is not a ping.</summary>
    private static async Task<string> NextEventAsync(StreamReader reader)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(Ct);
        timeout.CancelAfter(TimeSpan.FromSeconds(10));
        while (true)
        {
            var line = await reader.ReadLineAsync(timeout.Token) ?? throw new InvalidOperationException("Stream closed.");
            if (line.StartsWith("event: ", StringComparison.Ordinal) && line != "event: ping")
            {
                return line["event: ".Length..];
            }
        }
    }

    private async Task<Guid> StartAsync(string from, string to)
    {
        var detail = await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Post, "/api/v1/chats", from, new StartChatV1Request(to)));
        return detail.Chat.Id;
    }

    private async Task<HttpResponseMessage> UploadAsync(Guid chat, string userId, HttpContent content)
    {
        content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
        var request = new HttpRequestMessage(HttpMethod.Post, $"/api/v1/chats/{chat}/files") { Content = content };
        request.Headers.Add("Cookie", factory.SessionCookie(userId));
        request.Headers.Add("X-CSRF", "1");
        return await factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static Predicate<string> IsKeyOf(Guid chat)
    {
        var prefix = $"chat/{chat:N}/";
        return key => key.StartsWith(prefix, StringComparison.Ordinal);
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
