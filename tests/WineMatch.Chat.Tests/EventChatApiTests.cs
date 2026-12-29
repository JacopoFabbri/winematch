using System.Net;
using System.Net.Http.Json;
using WineMatch.Chat.Models;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.Tests;

/// <summary>The group chat of an event: opened once, with the people Events says, and followed as they change.</summary>
public sealed class EventChatApiTests : IClassFixture<ChatFactory>
{
    private readonly ChatFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public EventChatApiTests(ChatFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Sync_OpensTheChatOnlyWhenAsked_AndItsPeopleSeeItWithoutMessages()
    {
        var eventId = Guid.NewGuid();
        var (host, guest) = (User("host"), User("guest"));

        var notOpen = await SyncAsync(eventId, host, create: false, userIds: [guest.UserId]);
        var opened = await SyncAsync(eventId, host, create: true, userIds: [guest.UserId]);
        var again = await SyncAsync(eventId, host, create: true, userIds: [guest.UserId]);
        var listed = Assert.Single((await guest.ListAsync())!.Items);
        var detail = await (await guest.GetAsync(opened.ConversationId!.Value)).Content.ReadFromJsonAsync<ConversationDetail>(Json.Options, Ct);

        Assert.Null(notOpen.ConversationId);
        Assert.Equal(opened.ConversationId, again.ConversationId);
        Assert.Equal([host.UserId, guest.UserId], opened.ParticipantIds);
        Assert.Equal((eventId, "Festa", "Permanent"), (listed.EventId!.Value, listed.Title, listed.Status));
        Assert.Null(listed.ExpiresAt);
        Assert.Equal(2, detail!.Conversation.Participants.Count);
        // The repeated call changed nothing: nobody is told twice.
        Assert.Single(_factory.Publisher.OfType<ChatMembersChanged>(), m => m.ConversationId == opened.ConversationId);
    }

    [Fact]
    public async Task WhoStopsGoing_LosesTheChat_AndIsToldWithTheOthers()
    {
        var eventId = Guid.NewGuid();
        var (host, stays, leaves) = (User("host"), User("stays"), User("leaves"));
        var id = (await SyncAsync(eventId, host, create: true, userIds: [stays.UserId, leaves.UserId])).ConversationId!.Value;

        await SyncAsync(eventId, host, create: false, userIds: [stays.UserId]);
        var after = await leaves.GetAsync(id);

        Assert.Equal(ErrorCodes.ConversationNotFound, await ProblemReader.CodeAsync(after));
        Assert.Empty((await leaves.ListAsync())!.Items);
        var changes = _factory.Publisher.OfType<ChatMembersChanged>().Where(m => m.ConversationId == id).ToList();
        Assert.Equal(2, changes.Count);
        Assert.Equal([host.UserId, stays.UserId, leaves.UserId], changes[1].ParticipantIds);
    }

    [Fact]
    public async Task FullChat_KeepsWhoIsIn_AndTheFreePlaceGoesToTheFirstWaiting()
    {
        var eventId = Guid.NewGuid();
        var host = User("host");
        var people = Enumerable.Range(0, 5).Select(i => User("p" + i).UserId).ToList();
        await SyncAsync(eventId, host, create: true, userIds: people[..3]);

        var full = await SyncAsync(eventId, host, create: false, userIds: [people[4], .. people[..4]]);
        var freed = await SyncAsync(eventId, host, create: false, userIds: [people[4], people[0], people[2], people[3]]);

        Assert.Equal([host.UserId, .. people[..3]], full.ParticipantIds);
        Assert.Equal([host.UserId, people[0], people[2], people[4]], freed.ParticipantIds);
    }

    [Fact]
    public async Task TurnedOff_HidesTheChat_AndTurnedOnAgainBringsItBack()
    {
        var eventId = Guid.NewGuid();
        var (host, guest) = (User("host"), User("guest"));
        var opened = await SyncAsync(eventId, host, create: true, userIds: [guest.UserId]);

        var closed = await SyncAsync(eventId, host, create: false, userIds: [guest.UserId], open: false);
        var whileClosed = await guest.GetAsync(opened.ConversationId!.Value);
        var reopened = await SyncAsync(eventId, host, create: false, userIds: [guest.UserId]);

        Assert.Null(closed.ConversationId);
        Assert.Equal(HttpStatusCode.NotFound, whileClosed.StatusCode);
        Assert.Equal(opened.ConversationId, reopened.ConversationId);
        Assert.Equal(HttpStatusCode.OK, (await guest.GetAsync(opened.ConversationId.Value)).StatusCode);
    }

    [Fact]
    public async Task Messages_TellThePagesOnly_NoChatStartedNorPermanent()
    {
        var eventId = Guid.NewGuid();
        var (host, guest) = (User("host"), User("guest"));
        var id = (await SyncAsync(eventId, host, create: true, userIds: [guest.UserId])).ConversationId!.Value;
        var (hostDevice, guestDevice) = (await host.RegisterDeviceAsync(), await guest.RegisterDeviceAsync());

        await host.SendOkAsync(id, new SendMessageRequest(hostDevice.DeviceId, "Application", 0, [1], null));
        await guest.SendOkAsync(id, new SendMessageRequest(guestDevice.DeviceId, "Application", 0, [2], null));

        Assert.Equal(2, _factory.Publisher.OfType<ChatMessageSent>().Count(m => m.ConversationId == id));
        Assert.DoesNotContain(_factory.Publisher.OfType<ChatStarted>(), m => m.ConversationId == id);
        Assert.DoesNotContain(_factory.Publisher.OfType<ChatBecamePermanent>(), m => m.ConversationId == id);
    }

    [Fact]
    public async Task DeletedAccount_LeavesTheChatsOfOthers_AndTakesItsOwnWithIt()
    {
        var (host, guest) = (User("host"), User("guest"));
        var ofOthers = (await SyncAsync(Guid.NewGuid(), host, create: true, userIds: [guest.UserId])).ConversationId!.Value;
        var ofTheirs = (await SyncAsync(Guid.NewGuid(), guest, create: true, userIds: [host.UserId])).ConversationId!.Value;
        var guestDevice = await guest.RegisterDeviceAsync();
        await guest.SendOkAsync(ofOthers, new SendMessageRequest(guestDevice.DeviceId, "Application", 0, [2], null));

        (await guest.DeleteAsync("data")).EnsureSuccessStatusCode();
        var detail = await (await host.GetAsync(ofOthers)).Content.ReadFromJsonAsync<ConversationDetail>(Json.Options, Ct);

        Assert.Equal(host.UserId, Assert.Single(detail!.Conversation.Participants).UserId);
        Assert.Empty((await host.MessagesAsync(ofOthers))!.Items);
        Assert.False(_factory.Store.Exists(ofTheirs));
        Assert.Single(_factory.Publisher.OfType<ChatRemoved>(), m => m.ConversationId == ofTheirs);
    }

    [Fact]
    public async Task DeletedEvent_TakesTheChatWithIt_AndIsIdempotent()
    {
        var eventId = Guid.NewGuid();
        var host = User("host");
        var id = (await SyncAsync(eventId, host, create: true, userIds: [])).ConversationId!.Value;

        var client = _factory.CreateClient();
        (await client.DeleteAsync($"internal/chat/events/{eventId}/conversation", Ct)).EnsureSuccessStatusCode();
        (await client.DeleteAsync($"internal/chat/events/{eventId}/conversation", Ct)).EnsureSuccessStatusCode();

        Assert.False(_factory.Store.Exists(id));
        Assert.Single(_factory.Publisher.OfType<ChatRemoved>(), m => m.ConversationId == id);
    }

    [Fact]
    public async Task Sync_WithoutTheOrganizer_IsRejected()
    {
        var response = await _factory.CreateClient().PutAsJsonAsync($"internal/chat/events/{Guid.NewGuid()}/conversation", new SyncEventChatRequest(" ", "Festa", true, true, []), Json.Options, Ct);

        Assert.Equal(ErrorCodes.ValidationFailed, await ProblemReader.CodeAsync(response));
    }

    private ChatApi User(string name)
    {
        return new ChatApi(_factory.CreateClient(), name + "-" + Guid.NewGuid().ToString("N"));
    }

    private async Task<EventChatView> SyncAsync(Guid eventId, ChatApi host, bool create, IReadOnlyList<string> userIds, bool open = true)
    {
        var response = await _factory.CreateClient().PutAsJsonAsync($"internal/chat/events/{eventId}/conversation", new SyncEventChatRequest(host.UserId, "Festa", open, create, userIds), Json.Options, Ct);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<EventChatView>(Json.Options, Ct))!;
    }
}
