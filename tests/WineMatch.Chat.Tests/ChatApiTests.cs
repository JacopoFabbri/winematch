using System.Net;
using System.Net.Http.Json;
using WineMatch.Chat.Models;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.Tests;

public sealed class ChatApiTests : IClassFixture<ChatFactory>
{
    private readonly ChatFactory _factory;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public ChatApiTests(ChatFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Start_CreatesOneTemporaryChatPerPair_SeenByBothSides()
    {
        var (anna, bruno) = Users();

        var first = await anna.StartOkAsync(bruno.UserId);
        var again = await anna.StartOkAsync(bruno.UserId);
        var fromBruno = await bruno.StartOkAsync(anna.UserId);

        Assert.Equal(first.Conversation.Id, again.Conversation.Id);
        Assert.Equal(first.Conversation.Id, fromBruno.Conversation.Id);
        Assert.Equal("Temporary", first.Conversation.Status);
        Assert.Equal(anna.UserId, fromBruno.Conversation.StartedBy);
        Assert.Equal(first.Conversation.CreatedAt.AddDays(30), first.Conversation.ExpiresAt);
        Assert.Equal(0, first.Conversation.Epoch);
    }

    [Fact]
    public async Task Start_WithYourself_OrAUserWithoutProfile_IsRejected()
    {
        var (anna, _) = Users();

        var self = await anna.StartAsync(anna.UserId);
        var nobody = await anna.StartAsync("nobody-" + Guid.NewGuid());

        Assert.Equal(HttpStatusCode.BadRequest, self.StatusCode);
        Assert.Equal(ErrorCodes.ChatSelf, await ProblemReader.CodeAsync(self));
        Assert.Equal(HttpStatusCode.NotFound, nobody.StatusCode);
        Assert.Equal(ErrorCodes.ProfileNotFound, await ProblemReader.CodeAsync(nobody));
    }

    [Fact]
    public async Task Chat_IsHiddenFromTheRecipient_UntilTheFirstMessage()
    {
        var (anna, bruno) = Users();
        var chat = await anna.StartOkAsync(bruno.UserId);
        var device = await anna.RegisterDeviceAsync();

        Assert.Single((await anna.ListAsync())!.Items);
        Assert.Empty((await bruno.ListAsync())!.Items);

        await anna.SendOkAsync(chat.Conversation.Id, Application(device, 0));

        var brunoList = (await bruno.ListAsync())!;
        Assert.Equal(1, Assert.Single(brunoList.Items).Unread);
    }

    [Fact]
    public async Task FirstMessage_PublishesChatStarted_AndTheFirstReplyMakesTheChatPermanent()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var annaDevice = await anna.RegisterDeviceAsync();
        var brunoDevice = await bruno.RegisterDeviceAsync();

        await anna.SendOkAsync(chat.Id, Application(annaDevice, 0));
        await anna.SendOkAsync(chat.Id, Application(annaDevice, 0));
        var reply = await bruno.SendOkAsync(chat.Id, Application(brunoDevice, 0));
        await bruno.SendOkAsync(chat.Id, Application(brunoDevice, 0));

        var started = Assert.Single(_factory.Publisher.OfType<ChatStarted>(), s => s.ConversationId == chat.Id);
        Assert.Equal(bruno.UserId, started.RecipientId);
        var permanent = Assert.Single(_factory.Publisher.OfType<ChatBecamePermanent>(), p => p.ConversationId == chat.Id);
        Assert.Equal(anna.UserId, permanent.StartedBy);
        Assert.Equal(bruno.UserId, permanent.RepliedBy);
        Assert.Equal("Permanent", reply.Conversation.Status);
        Assert.Null(reply.Conversation.ExpiresAt);
        Assert.Equal(4, _factory.Publisher.OfType<ChatMessageSent>().Count(m => m.ConversationId == chat.Id));
    }

    [Fact]
    public async Task EventInvite_StartsATemporaryChat_TellsTheRecipientOnce_AndOnlyAWrittenReplyMakesItPermanent()
    {
        var (anna, bruno) = Users();
        var eventId = Guid.NewGuid();
        var annaDevice = await anna.RegisterDeviceAsync();
        var brunoDevice = await bruno.RegisterDeviceAsync();

        var invited = await InviteOkAsync(anna, bruno.UserId, eventId);
        var again = await InviteOkAsync(anna, bruno.UserId, eventId);
        await anna.SendOkAsync(invited.Conversation.Id, Application(annaDevice, 0));
        var seenByBruno = Assert.Single((await bruno.ListAsync())!.Items);
        var reply = await bruno.SendOkAsync(invited.Conversation.Id, Application(brunoDevice, 0));

        Assert.Equal("Temporary", invited.Conversation.Status);
        var attached = Assert.Single(again.Events);
        Assert.Equal(eventId, attached.EventId);
        Assert.Equal(anna.UserId, attached.SenderUserId);
        Assert.Equal(invited.Conversation.Id, seenByBruno.Id);
        Assert.Single(_factory.Publisher.OfType<ChatStarted>(), s => s.ConversationId == invited.Conversation.Id);
        Assert.Equal("Permanent", reply.Conversation.Status);
    }

    [Fact]
    public async Task Commit_MovesTheEpoch_DeliversTheWelcome_AndAStaleCommitIsRefused()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var annaDevice = await anna.RegisterDeviceAsync();
        var brunoDevice = await bruno.RegisterDeviceAsync();
        var packageId = Guid.NewGuid();
        (await bruno.UploadKeyPackagesAsync(brunoDevice.DeviceId, new KeyPackageUpload(packageId, [9], false))).EnsureSuccessStatusCode();

        var claimed = Assert.Single(await anna.ClaimAsync(chat.Id, brunoDevice.DeviceId));
        var commit = new SendMessageRequest(annaDevice.DeviceId, "Commit", 0, [7], [new WelcomeUpload(brunoDevice.DeviceId, claimed.KeyPackageId, [8])]);
        var sent = await anna.SendOkAsync(chat.Id, commit);
        var stale = await anna.SendAsync(chat.Id, commit with { Welcomes = [] });
        var oldEpochApplication = await anna.SendAsync(chat.Id, Application(annaDevice, 0));

        Assert.Equal(packageId, claimed.KeyPackageId);
        Assert.Equal(1, sent.Conversation.Epoch);
        Assert.Equal(HttpStatusCode.Conflict, stale.StatusCode);
        Assert.Equal(ErrorCodes.ChatEpochConflict, await ProblemReader.CodeAsync(stale));
        Assert.Equal(HttpStatusCode.Conflict, oldEpochApplication.StatusCode);

        var welcome = Assert.Single((await bruno.WelcomesAsync(brunoDevice.DeviceId))!);
        Assert.Equal(chat.Id, welcome.ConversationId);
        Assert.Equal(sent.Seq, welcome.CommitSeq);
        Assert.Equal(0, welcome.CommitEpoch);
        Assert.Equal(packageId, welcome.KeyPackageId);
        Assert.Equal([8], welcome.Data);
        (await bruno.DeleteAsync($"devices/{brunoDevice.DeviceId}/welcomes/{welcome.Id}")).EnsureSuccessStatusCode();
        Assert.Empty((await bruno.WelcomesAsync(brunoDevice.DeviceId))!);

        var messages = (await bruno.MessagesAsync(chat.Id))!;
        var message = Assert.Single(messages.Items);
        Assert.Equal("Commit", message.Kind);
        Assert.Equal(annaDevice.DeviceId, message.SenderDeviceId);
        Assert.Equal([7], message.Data);
    }

    [Fact]
    public async Task Welcome_ForADeviceOutsideTheChat_IsRejected()
    {
        var (anna, bruno) = Users();
        var (carla, _) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var annaDevice = await anna.RegisterDeviceAsync();
        var carlaDevice = await carla.RegisterDeviceAsync();

        var response = await anna.SendAsync(chat.Id, new SendMessageRequest(annaDevice.DeviceId, "Commit", 0, [7], [new WelcomeUpload(carlaDevice.DeviceId, Guid.NewGuid(), [8])]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(ErrorCodes.ValidationFailed, await ProblemReader.CodeAsync(response));
    }

    [Fact]
    public async Task KeyPackages_AreSingleUse_ThenTheLastResortIsReused_AndOnlyForDevicesOfTheChat()
    {
        var (anna, bruno) = Users();
        var (carla, _) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var brunoDevice = await bruno.RegisterDeviceAsync();
        var carlaDevice = await carla.RegisterDeviceAsync();
        var single = Guid.NewGuid();
        var lastResort = Guid.NewGuid();
        (await bruno.UploadKeyPackagesAsync(brunoDevice.DeviceId, new KeyPackageUpload(single, [1], false), new KeyPackageUpload(lastResort, [2], true))).EnsureSuccessStatusCode();
        (await carla.UploadKeyPackagesAsync(carlaDevice.DeviceId, new KeyPackageUpload(Guid.NewGuid(), [3], false))).EnsureSuccessStatusCode();

        var first = await anna.ClaimAsync(chat.Id, brunoDevice.DeviceId, carlaDevice.DeviceId);
        var second = await anna.ClaimAsync(chat.Id, brunoDevice.DeviceId);
        var third = await anna.ClaimAsync(chat.Id, brunoDevice.DeviceId);

        Assert.Equal(single, Assert.Single(first).KeyPackageId);
        Assert.Equal(lastResort, Assert.Single(second).KeyPackageId);
        Assert.Equal(lastResort, Assert.Single(third).KeyPackageId);
        var count = await _factory.CreateClient().GetFromJsonAsync<KeyPackageCount>($"internal/chat/users/{bruno.UserId}/devices/{brunoDevice.DeviceId}/key-packages", Json.Options, Ct);
        Assert.Equal(new KeyPackageCount(0, true), count);
    }

    [Fact]
    public async Task Devices_AreLimited_AndBelongToTheirUser()
    {
        var (anna, bruno) = Users();
        var devices = new List<DeviceView>();
        for (var i = 0; i < 3; i++)
        {
            devices.Add(await anna.RegisterDeviceAsync());
        }

        var fourth = await anna.PostJsonAsync("devices", new RegisterDeviceRequest([1]));
        var noKey = await bruno.PostJsonAsync("devices", new RegisterDeviceRequest([]));
        var othersDevice = await bruno.UploadKeyPackagesAsync(devices[0].DeviceId, new KeyPackageUpload(Guid.NewGuid(), [1], false));

        Assert.Equal(HttpStatusCode.Conflict, fourth.StatusCode);
        Assert.Equal(ErrorCodes.DeviceLimitReached, await ProblemReader.CodeAsync(fourth));
        Assert.Equal(HttpStatusCode.BadRequest, noKey.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, othersDevice.StatusCode);
        Assert.Equal(ErrorCodes.DeviceNotFound, await ProblemReader.CodeAsync(othersDevice));

        (await anna.DeleteAsync($"devices/{devices[0].DeviceId}")).EnsureSuccessStatusCode();
        (await anna.PostJsonAsync("devices", new RegisterDeviceRequest([1]))).EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task OutsidersAndSendingFromAnotherUsersDevice_AreRejected()
    {
        var (anna, bruno) = Users();
        var (carla, _) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var annaDevice = await anna.RegisterDeviceAsync();

        var outsider = await carla.GetAsync(chat.Id);
        var borrowed = await bruno.SendAsync(chat.Id, Application(annaDevice, 0));

        Assert.Equal(HttpStatusCode.NotFound, outsider.StatusCode);
        Assert.Equal(ErrorCodes.ConversationNotFound, await ProblemReader.CodeAsync(outsider));
        Assert.Equal(HttpStatusCode.NotFound, borrowed.StatusCode);
        Assert.Equal(ErrorCodes.DeviceNotFound, await ProblemReader.CodeAsync(borrowed));
    }

    [Fact]
    public async Task Read_ClearsTheUnreadCount_AndPublishesTheReceipt()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var annaDevice = await anna.RegisterDeviceAsync();
        await anna.SendOkAsync(chat.Id, Application(annaDevice, 0));
        await anna.SendOkAsync(chat.Id, Application(annaDevice, 0));
        Assert.Equal(2, Assert.Single((await bruno.ListAsync())!.Items).Unread);

        (await bruno.PostAsync($"conversations/{chat.Id}/read")).EnsureSuccessStatusCode();
        (await bruno.PostAsync($"conversations/{chat.Id}/typing")).EnsureSuccessStatusCode();

        var view = Assert.Single((await bruno.ListAsync())!.Items);
        Assert.Equal(0, view.Unread);
        Assert.NotNull(view.Participants.Single(p => p.UserId == bruno.UserId).LastReadAt);
        Assert.Contains(_factory.Publisher.OfType<ChatRead>(), r => r.ConversationId == chat.Id && r.ReaderId == bruno.UserId);
        Assert.Contains(_factory.Publisher.OfType<ChatTyping>(), t => t.ConversationId == chat.Id && t.UserId == bruno.UserId);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task ReadReceiptsOff_OnEitherSide_HideTheReadTimeFromBoth_ButNotTheUnreadCount(bool readerTurnsThemOff)
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        await anna.SendOkAsync(chat.Id, Application(await anna.RegisterDeviceAsync(), 0));
        await bruno.SendOkAsync(chat.Id, Application(await bruno.RegisterDeviceAsync(), 0));
        (await (readerTurnsThemOff ? bruno : anna).SavePreferencesAsync(false, true)).EnsureSuccessStatusCode();

        (await anna.PostAsync($"conversations/{chat.Id}/read")).EnsureSuccessStatusCode();
        (await bruno.PostAsync($"conversations/{chat.Id}/read")).EnsureSuccessStatusCode();

        foreach (var (viewer, other) in new[] { (anna, bruno), (bruno, anna) })
        {
            var view = Assert.Single((await viewer.ListAsync())!.Items);
            Assert.Equal(0, view.Unread);
            Assert.NotNull(view.Participants.Single(p => p.UserId == viewer.UserId).LastReadAt);
            Assert.Null(view.Participants.Single(p => p.UserId == other.UserId).LastReadAt);
            var detail = await (await viewer.GetAsync(chat.Id)).Content.ReadFromJsonAsync<ConversationDetail>(Json.Options, Ct);
            Assert.Null(detail!.Conversation.Participants.Single(p => p.UserId == other.UserId).LastReadAt);
        }

        // Only the reader's own pages hear about it: the others do not learn the time from the live event.
        var read = Assert.Single(_factory.Publisher.OfType<ChatRead>(), r => r.ConversationId == chat.Id && r.ReaderId == bruno.UserId);
        Assert.Equal([bruno.UserId], read.ParticipantIds);
    }

    [Fact]
    public async Task TypingOff_OnEitherSide_IsNotPublished()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        await bruno.SavePreferencesAsync(true, false);

        (await anna.PostAsync($"conversations/{chat.Id}/typing")).EnsureSuccessStatusCode();
        (await bruno.PostAsync($"conversations/{chat.Id}/typing")).EnsureSuccessStatusCode();
        Assert.DoesNotContain(_factory.Publisher.OfType<ChatTyping>(), t => t.ConversationId == chat.Id);

        await bruno.SavePreferencesAsync(true, true);
        (await anna.PostAsync($"conversations/{chat.Id}/typing")).EnsureSuccessStatusCode();
        Assert.Equal([bruno.UserId], Assert.Single(_factory.Publisher.OfType<ChatTyping>(), t => t.ConversationId == chat.Id).ParticipantIds);
    }

    [Fact]
    public async Task Preferences_AreOnUntilSaved_AndBothValuesAreRequired()
    {
        var (anna, _) = Users();

        var initial = await anna.PreferencesAsync();
        var missing = await anna.SavePreferencesAsync(null, null);
        await anna.SavePreferencesAsync(false, true);

        Assert.Equal(new ChatPreferencesView(true, true), initial);
        Assert.Equal(ErrorCodes.ValidationFailed, await ProblemReader.CodeAsync(missing));
        Assert.Equal(new ChatPreferencesView(false, true), await anna.PreferencesAsync());
    }

    [Fact]
    public async Task ExpiredChat_IsGone_IsDeletedWithItsFiles_AndANewOneCanStart()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        (await anna.PostJsonAsync($"conversations/{chat.Id}/files", new RegisterFileRequest(Guid.NewGuid(), "chat/x/file-1.bin", 10))).EnsureSuccessStatusCode();
        _factory.Store.Expire(chat.Id, DateTimeOffset.UtcNow.AddMinutes(-1));

        var gone = await anna.GetAsync(chat.Id);
        Assert.Equal(HttpStatusCode.NotFound, gone.StatusCode);

        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            await scope.ServiceProvider.GetRequiredService<WineMatch.Chat.Services.INT.IChatMaintenanceService>().DeleteExpiredAsync(Ct);
        }

        Assert.False(_factory.Store.Exists(chat.Id));
        var removed = Assert.Single(_factory.Publisher.OfType<ChatRemoved>(), r => r.ConversationId == chat.Id);
        Assert.Equal(["chat/x/file-1.bin"], removed.StorageKeys);

        var fresh = await anna.StartOkAsync(bruno.UserId);
        Assert.NotEqual(chat.Id, fresh.Conversation.Id);
    }

    [Fact]
    public async Task Files_AreRegisteredAndReadOnlyInsideTheChat()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var fileId = Guid.NewGuid();
        (await anna.PostJsonAsync($"conversations/{chat.Id}/files", new RegisterFileRequest(fileId, "chat/a/b.bin", 42))).EnsureSuccessStatusCode();

        var file = await _factory.CreateClient().GetFromJsonAsync<FileView>($"internal/chat/users/{bruno.UserId}/conversations/{chat.Id}/files/{fileId}", Json.Options, Ct);
        var missing = await _factory.CreateClient().GetAsync($"internal/chat/users/{bruno.UserId}/conversations/{chat.Id}/files/{Guid.NewGuid()}", Ct);

        Assert.Equal("chat/a/b.bin", file!.StorageKey);
        Assert.Equal(HttpStatusCode.NotFound, missing.StatusCode);
        Assert.Equal(ErrorCodes.ChatFileNotFound, await ProblemReader.CodeAsync(missing));
    }

    [Fact]
    public async Task DeleteUserData_RemovesDevicesAndChats_ForBothSides()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var device = await anna.RegisterDeviceAsync();
        await anna.SendOkAsync(chat.Id, Application(device, 0));

        (await anna.SavePreferencesAsync(false, false)).EnsureSuccessStatusCode();

        var deletion = await (await anna.DeleteAsync("data")).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);
        var again = await (await anna.DeleteAsync("data")).Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(new UserDataDeletion(1, 0, 1, 1), deletion);
        Assert.Equal(new UserDataDeletion(0, 0, 0, 0), again);
        Assert.Empty((await bruno.ListAsync())!.Items);
    }

    [Fact]
    public async Task BrokerDown_DoesNotFailTheMessage()
    {
        var (anna, bruno) = Users();
        var chat = (await anna.StartOkAsync(bruno.UserId)).Conversation;
        var device = await anna.RegisterDeviceAsync();
        _factory.Publisher.Fail = true;
        try
        {
            await anna.SendOkAsync(chat.Id, Application(device, 0));
        }
        finally
        {
            _factory.Publisher.Fail = false;
        }

        Assert.Single((await bruno.MessagesAsync(chat.Id))!.Items);
    }

    private (ChatApi First, ChatApi Second) Users()
    {
        var first = "u-" + Guid.NewGuid();
        var second = "u-" + Guid.NewGuid();
        _factory.Profiles.Add(first);
        _factory.Profiles.Add(second);
        var http = _factory.CreateClient();
        return (new ChatApi(http, first), new ChatApi(http, second));
    }

    private static async Task<ConversationDetail> InviteOkAsync(ChatApi from, string toUserId, Guid eventId)
    {
        var response = await from.PostJsonAsync("conversations/event-invites", new SendEventInviteRequest(toUserId, eventId));
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<ConversationDetail>(Json.Options, Ct))!;
    }

    private static SendMessageRequest Application(DeviceView device, long epoch)
    {
        return new SendMessageRequest(device.DeviceId, "Application", epoch, [1, 2, 3], null);
    }
}
