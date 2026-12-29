using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WineMatch.Api.Models.Events;
using WineMatch.Api.Models.Profiles;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;

namespace WineMatch.Api.Tests;

/// <summary>The group chat of an event through the gateway: who opens it, who is in, and what a block changes.</summary>
public sealed class EventChatTests : IAsyncDisposable
{
    private readonly ApiFactory _factory = new();

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public ValueTask DisposeAsync()
    {
        return _factory.DisposeAsync();
    }

    [Fact]
    public async Task OnlyTheOrganizerOpensIt_AndWhoGoesIsIn()
    {
        var eventId = await CreateEventAsync();
        await AnswerAsync(eventId, "anna", "Going");
        await AnswerAsync(eventId, "bruno", "Maybe");

        var before = await ChatOfAsync(eventId, "anna");
        var byAnna = await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "anna");
        var opened = await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"));
        var again = await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"));
        var chat = (await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Get, $"/api/v1/chats/{opened.ChatId}", "anna"))).Chat;

        Assert.Equal(new EventChatResult("NotOpen", null), before);
        Assert.Equal(HttpStatusCode.NotFound, byAnna.StatusCode);
        Assert.Equal("Open", opened.Status);
        Assert.Equal(opened, again);
        Assert.Equal(opened, await ChatOfAsync(eventId, "anna"));
        Assert.Equal(new EventChatResult("NotGoing", null), await ChatOfAsync(eventId, "bruno"));
        Assert.Equal((eventId, "Degustazione", "host"), (chat.EventId!.Value, chat.Title, chat.StartedBy));
        Assert.Equal(["host", "anna"], chat.Participants.Select(p => p.UserId));
    }

    [Fact]
    public async Task AnswersFollowed_ByTheMessageOfTheService_BringInAndTakeOut()
    {
        var eventId = await CreateEventAsync();
        var chatId = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"))).ChatId;

        await AnswerAsync(eventId, "anna", "Going");
        await FollowAsync(eventId);
        var entered = await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chatId}", "anna");
        await SendAsync(HttpMethod.Delete, $"/api/v1/events/{eventId}/answer", "anna");
        await FollowAsync(eventId);
        var left = await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chatId}", "anna");

        Assert.Equal(HttpStatusCode.OK, entered.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, left.StatusCode);
    }

    [Fact]
    public async Task FullChat_IsSaid_ToWhoGoesButHasNoPlace()
    {
        _factory.Chat.MaxEventParticipants = 2;
        var eventId = await CreateEventAsync();
        await AnswerAsync(eventId, "anna", "Going");
        await AnswerAsync(eventId, "bruno", "Going");
        await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host");

        Assert.Equal("Open", (await ChatOfAsync(eventId, "anna")).Status);
        Assert.Equal(new EventChatResult("Full", null), await ChatOfAsync(eventId, "bruno"));
    }

    [Fact]
    public async Task OptionOff_IsRefusedToTheOrganizer_AndOffForAll()
    {
        var eventId = await CreateEventAsync(groupChat: false);

        var opened = await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host");

        Assert.Equal(HttpStatusCode.Conflict, opened.StatusCode);
        Assert.Contains("EVENT_GROUP_CHAT_DISABLED", await opened.Content.ReadAsStringAsync(Ct), StringComparison.Ordinal);
        Assert.Equal(new EventChatResult("Off", null), await ChatOfAsync(eventId, "host"));
    }

    [Fact]
    public async Task ChangedEvent_RenamesTheChat_AlsoSavedWhenChatIsDown()
    {
        var eventId = await CreateEventAsync();
        var chatId = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"))).ChatId;

        await SendAsync(HttpMethod.Put, $"/api/v1/events/{eventId}", "host", NewRequest("Cena"));
        var renamed = (await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chatId}", "host"))).Chat.Title;
        _factory.Chat.FailEventSync = true;
        var whileDown = await SendAsync(HttpMethod.Put, $"/api/v1/events/{eventId}", "host", NewRequest("Pranzo"));

        Assert.Equal("Cena", renamed);
        Assert.Equal(HttpStatusCode.OK, whileDown.StatusCode);
    }

    [Fact]
    public async Task DeletedEvent_TakesTheChat_AlsoWhenOnlyAnAnswerIsFollowed()
    {
        var (first, second) = (await CreateEventAsync(), await CreateEventAsync());
        var firstChat = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{first}/chat", "host"))).ChatId;
        var secondChat = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{second}/chat", "host"))).ChatId;
        await SendAsync(HttpMethod.Delete, $"/api/v1/events/{first}", "host");
        await SendAsync(HttpMethod.Delete, $"/api/v1/events/{second}", "host");

        using (var scope = _factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<IEventChatService>().DeleteAsync(first, Ct);
        }

        await FollowAsync(second);

        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/v1/chats/{firstChat}", "host")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await SendAsync(HttpMethod.Get, $"/api/v1/chats/{secondChat}", "host")).StatusCode);
    }

    [Fact]
    public async Task Block_KeepsTheGroupVisible_AndMarksTheBlockedPerson()
    {
        _factory.Profiles.AddProfile(NewProfile("anna"));
        _factory.Profiles.AddProfile(NewProfile("bruno"));
        var eventId = await CreateEventAsync();
        await AnswerAsync(eventId, "anna", "Going");
        await AnswerAsync(eventId, "bruno", "Going");
        var chatId = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"))).ChatId;

        await SendAsync(HttpMethod.Put, "/api/v1/blocks/bruno", "anna");
        var forAnna = (await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chatId}", "anna"))).Chat;
        var forHost = (await ReadAsync<ChatDetailResult>(await SendAsync(HttpMethod.Get, $"/api/v1/chats/{chatId}", "host"))).Chat;
        var list = await ReadAsync<ChatPageResult>(await SendAsync(HttpMethod.Get, "/api/v1/chats", "bruno"));

        Assert.Equal(["bruno"], forAnna.Participants.Where(p => p.Hidden).Select(p => p.UserId));
        Assert.DoesNotContain(forHost.Participants, p => p.Hidden);
        Assert.Equal(["anna"], Assert.Single(list.Items).Participants.Where(p => p.Hidden).Select(p => p.UserId));
    }

    [Fact]
    public async Task Report_FromTheGroup_NamesThePersonChosen()
    {
        _factory.Profiles.AddProfile(NewProfile("bruno"));
        var eventId = await CreateEventAsync();
        await AnswerAsync(eventId, "anna", "Going");
        await AnswerAsync(eventId, "bruno", "Going");
        var chatId = (await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Post, $"/api/v1/events/{eventId}/chat", "host"))).ChatId.ToString();

        var nobody = await SendAsync(HttpMethod.Post, "/api/v1/reports", "anna", new CreateReportV1Request("Chat", chatId, null, "Spam", null, "testo"));
        var created = await ReadAsync<ReportCreatedResult>(await SendAsync(HttpMethod.Post, "/api/v1/reports", "anna", new CreateReportV1Request("Chat", chatId, "bruno", "Spam", null, "testo")));

        Assert.Equal(HttpStatusCode.BadRequest, nobody.StatusCode);
        Assert.Equal("bruno", (await _factory.Profiles.GetReportAsync(created.Id, Ct)).OwnerId);
    }

    private async Task<Guid> CreateEventAsync(bool groupChat = true)
    {
        var start = new DateTimeOffset(2027, 3, 1, 19, 0, 0, TimeSpan.Zero);
        var created = await _factory.Events.CreateAsync("host", new SaveEventDto(Guid.NewGuid(), "Degustazione", null, start, null, "Public", new EventCityDto("R44915", "Milano", "IT"), null, new EventOptionsDto(true, false, false, groupChat), null, []), Ct);
        return created.Id;
    }

    private static SaveEventV1Request NewRequest(string title)
    {
        var start = new DateTimeOffset(2027, 3, 1, 19, 0, 0, TimeSpan.Zero);
        return new SaveEventV1Request(title, null, start, null, "Public", new EventCityV1("R44915", "Milano", "IT"), null, new EventOptionsV1(true, false, false, true), null);
    }

    private static ProfileDto NewProfile(string userId)
    {
        return new ProfileDto(userId, userId, new DateOnly(1990, 1, 1), "Woman", new ProfileCity("R44915", "Milano", "Lombardia", "IT", 45.46, 9.19), null, DateTimeOffset.UtcNow);
    }

    private async Task AnswerAsync(Guid eventId, string userId, string answer)
    {
        (await SendAsync(HttpMethod.Put, $"/api/v1/events/{eventId}/answer", userId, new AnswerV1Request(answer))).EnsureSuccessStatusCode();
    }

    /// <summary>What the consumer of <c>EventAnswered</c> does.</summary>
    private async Task FollowAsync(Guid eventId)
    {
        using var scope = _factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<IEventChatService>().FollowAsync(eventId, Ct);
    }

    private async Task<EventChatResult> ChatOfAsync(Guid eventId, string userId)
    {
        return await ReadAsync<EventChatResult>(await SendAsync(HttpMethod.Get, $"/api/v1/events/{eventId}/chat", userId));
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string userId, object? body = null)
    {
        var request = new HttpRequestMessage(method, path) { Content = body is null ? null : JsonContent.Create(body) };
        request.Headers.Add("Cookie", _factory.SessionCookie(userId));
        request.Headers.Add("X-CSRF", "1");
        return await _factory.CreateNoRedirectClient().SendAsync(request, Ct);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response)
    {
        Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync(Ct));
        return (await response.Content.ReadFromJsonAsync<T>(JsonSerializerOptions.Web, Ct))!;
    }
}
