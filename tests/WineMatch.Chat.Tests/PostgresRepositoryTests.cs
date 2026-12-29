using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories;
using WineMatch.Chat.Repositories.IMPL;

namespace WineMatch.Chat.Tests;

/// <summary>Real PostgreSQL with the real migrations. Skipped when Docker is not available.</summary>
public sealed class PostgresRepositoryTests : IAsyncLifetime
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private PostgreSqlContainer? _postgres;

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    public async ValueTask InitializeAsync()
    {
        try
        {
            _postgres = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _postgres.StartAsync(Ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _postgres = null;
            return;
        }

        await using var db = NewContext();
        await db.Database.MigrateAsync(Ct);
    }

    public async ValueTask DisposeAsync()
    {
        if (_postgres is not null)
        {
            await _postgres.DisposeAsync();
        }
    }

    [Fact]
    public async Task Migrations_MatchTheModel()
    {
        RequireDocker();
        await using var db = NewContext();

        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Fact]
    public async Task Commit_AdvancesTheEpochOnce_WithItsWelcomes_AndTheLoserStoresNothing()
    {
        RequireDocker();
        await using var db = NewContext();
        var (chat, anna, bruno) = await SeedChatAsync(db);
        var messages = new PostgresMessageRepository(db);
        WelcomeUpload[] welcomes = [new(bruno.DeviceId, Guid.NewGuid(), [5])];

        var won = await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Commit, 0, [1], Now), welcomes, Now, Ct);
        var lost = await messages.AddAsync(MlsMessage.Create(chat.Id, bruno, MessageKind.Commit, 0, [2], Now), [], Now, Ct);
        var application = await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Application, 1, [3], Now), [], Now, Ct);

        Assert.NotNull(won);
        Assert.Null(lost);
        Assert.True(application > won);
        Assert.Equal(1, (await db.Conversations.AsNoTracking().SingleAsync(c => c.Id == chat.Id, Ct)).Epoch);
        var list = await messages.ListAsync(chat.Id, 0, 10, Ct);
        Assert.Equal([won!.Value, application!.Value], list.Items.Select(m => m.Seq));
        var welcome = Assert.Single(await messages.ListWelcomesAsync(bruno.DeviceId, Ct));
        Assert.Equal(won, welcome.CommitSeq);
        Assert.Equal(0, welcome.CommitEpoch);

        // A later commit (e.g. a group made again) carries its own server epoch to the welcomed device.
        var reset = await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Commit, 1, [4], Now), welcomes, Now, Ct);
        var later = (await messages.ListWelcomesAsync(bruno.DeviceId, Ct)).Single(w => w.CommitSeq == reset);
        Assert.Equal(1, later.CommitEpoch);
    }

    [Fact]
    public async Task Claim_TakesTheOldestSingleUsePackage_ThenTheLastResort()
    {
        RequireDocker();
        await using var db = NewContext();
        var (_, anna, _) = await SeedChatAsync(db);
        var packages = new PostgresKeyPackageRepository(db);
        var older = new KeyPackageUpload(Guid.NewGuid(), [1], false);
        var newer = new KeyPackageUpload(Guid.NewGuid(), [2], false);
        var lastResort = new KeyPackageUpload(Guid.NewGuid(), [3], true);
        await packages.AddAsync([StoredKeyPackage.Create(anna, older, Now), StoredKeyPackage.Create(anna, newer, Now.AddSeconds(1)), StoredKeyPackage.Create(anna, lastResort, Now)], Ct);
        await packages.AddAsync([StoredKeyPackage.Create(anna, older, Now)], Ct);

        Assert.Equal(new KeyPackageCount(2, true), await packages.CountAsync(anna.DeviceId, Ct));
        Assert.Equal(older.Id, (await packages.ClaimAsync(anna.DeviceId, Ct))!.Id);
        Assert.Equal(newer.Id, (await packages.ClaimAsync(anna.DeviceId, Ct))!.Id);
        Assert.Equal(lastResort.Id, (await packages.ClaimAsync(anna.DeviceId, Ct))!.Id);
        Assert.Equal(lastResort.Id, (await packages.ClaimAsync(anna.DeviceId, Ct))!.Id);
    }

    [Fact]
    public async Task UnreadAndVisibility_FollowReadsAndMessages()
    {
        RequireDocker();
        await using var db = NewContext();
        var (chat, anna, bruno) = await SeedChatAsync(db);
        var conversations = new PostgresConversationRepository(db);
        var messages = new PostgresMessageRepository(db);

        var page = PageRequest.Create(1, 20);
        Assert.Equal(1, (await conversations.ListForUserAsync(anna.UserId, Now, page, Ct)).Total);
        Assert.Equal(0, (await conversations.ListForUserAsync(bruno.UserId, Now, page, Ct)).Total);

        await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Application, 0, [1], Now.AddMinutes(1)), [], Now, Ct);
        await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Application, 0, [1], Now.AddMinutes(3)), [], Now, Ct);
        await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Commit, 0, [1], Now.AddMinutes(4)), [], Now, Ct);
        await conversations.SetLastMessageAsync(chat.Id, Now.AddMinutes(3), Ct);
        await conversations.MarkReadAsync(chat.Id, bruno.UserId, Now.AddMinutes(2), Ct);

        Assert.Equal(1, (await conversations.ListForUserAsync(bruno.UserId, Now, page, Ct)).Total);
        Assert.Equal(1, (await conversations.CountUnreadAsync(bruno.UserId, [chat.Id], Ct))[chat.Id]);
        Assert.Empty(await conversations.CountUnreadAsync(anna.UserId, [chat.Id], Ct));
        Assert.Equal(0, (await conversations.ListForUserAsync(bruno.UserId, Now.AddDays(31), page, Ct)).Total);
        Assert.Equal([chat.Id], await conversations.ListExpiredAsync(Now.AddDays(31), 10, Ct));

        Assert.True(await conversations.MakePermanentAsync(chat.Id, Ct));
        Assert.False(await conversations.MakePermanentAsync(chat.Id, Ct));
        Assert.Empty(await conversations.ListExpiredAsync(Now.AddDays(31), 10, Ct));
    }

    [Fact]
    public async Task DeleteChat_CascadesToEverythingInIt_AndDeviceDeletionToItsPackages()
    {
        RequireDocker();
        await using var db = NewContext();
        var (chat, anna, bruno) = await SeedChatAsync(db);
        var messages = new PostgresMessageRepository(db);
        await messages.AddAsync(MlsMessage.Create(chat.Id, anna, MessageKind.Commit, 0, [1], Now), [new WelcomeUpload(bruno.DeviceId, Guid.NewGuid(), [1])], Now, Ct);
        await new PostgresChatFileRepository(db).AddAsync(ChatFile.Create(chat.Id, anna.UserId, new RegisterFileRequest(Guid.NewGuid(), "chat/k.bin", 1), Now), Ct);
        await new PostgresKeyPackageRepository(db).AddAsync([StoredKeyPackage.Create(bruno, new KeyPackageUpload(Guid.NewGuid(), [1], false), Now)], Ct);

        Assert.True(await new PostgresConversationRepository(db).DeleteAsync(chat.Id, Ct));
        Assert.True(await new PostgresDeviceRepository(db).DeleteAsync(bruno.UserId, bruno.DeviceId, Ct));

        Assert.Equal(0, await db.Participants.CountAsync(Ct));
        Assert.Equal(0, await db.Messages.CountAsync(Ct));
        Assert.Equal(0, await db.Welcomes.CountAsync(Ct));
        Assert.Equal(0, await db.Files.CountAsync(Ct));
        Assert.Equal(0, await db.KeyPackages.CountAsync(Ct));
    }

    [Fact]
    public async Task TryAdd_ForAnExistingPair_ReturnsFalse()
    {
        RequireDocker();
        await using var db = NewContext();
        var (chat, anna, bruno) = await SeedChatAsync(db);
        var conversations = new PostgresConversationRepository(db);
        var duplicate = Conversation.CreateDirect(bruno.UserId, anna.UserId, Now, TimeSpan.FromDays(30));

        Assert.False(await conversations.TryAddAsync(duplicate, [Participant.Create(duplicate.Id, bruno.UserId, Now)], Ct));
        Assert.Equal(chat.Id, (await conversations.FindDirectAsync(chat.DirectKey!, Ct))!.Id);
    }

    [Fact]
    public async Task EventChat_ChangesItsPeople_HidesWhenClosed_AndForgetsADeletedAccount()
    {
        RequireDocker();
        await using var db = NewContext();
        var conversations = new PostgresConversationRepository(db);
        var eventChats = new PostgresEventChatRepository(db);
        var messages = new PostgresMessageRepository(db);
        var devices = new PostgresDeviceRepository(db);
        var files = new PostgresChatFileRepository(db);
        var eventId = Guid.NewGuid();
        var (host, guest, late) = ("host-" + eventId, "guest-" + eventId, "late-" + eventId);
        var guestDevice = Device.Create(guest, [1], Now);
        await devices.AddAsync(guestDevice, Ct);
        var chat = Conversation.CreateForEvent(eventId, host, "Festa", Now);
        Participant[] first = [Participant.Create(chat.Id, host, Now), Participant.Create(chat.Id, guest, Now)];

        Assert.True(await conversations.TryAddAsync(chat, first, Ct));
        Assert.False(await conversations.TryAddAsync(Conversation.CreateForEvent(eventId, host, "Festa", Now), [], Ct));
        await messages.AddAsync(MlsMessage.Create(chat.Id, guestDevice, MessageKind.Commit, 0, [1], Now), [new(guestDevice.DeviceId, Guid.NewGuid(), [5])], Now, Ct);
        await messages.AddAsync(MlsMessage.Create(chat.Id, guestDevice, MessageKind.Application, 1, [2], Now), [], Now, Ct);
        await files.AddAsync(ChatFile.Create(chat.Id, guest, new RegisterFileRequest(Guid.NewGuid(), "key-" + eventId, 3), Now), Ct);
        await eventChats.ChangeParticipantsAsync(chat.Id, [Participant.Create(chat.Id, late, Now.AddMinutes(1)), Participant.Create(chat.Id, host, Now)], [guest], Ct);

        Assert.Equal([host, late], (await conversations.ListParticipantsAsync(chat.Id, Ct)).Select(p => p.UserId));
        // The welcome not read yet would have opened the group to who left.
        Assert.Empty(await messages.ListWelcomesAsync(guestDevice.DeviceId, Ct));
        // Who enters later has nothing to read of what came before.
        Assert.Empty(await conversations.CountUnreadAsync(late, [chat.Id], Ct));
        Assert.Equal(1, (await conversations.CountUnreadAsync(host, [chat.Id], Ct))[chat.Id]);
        Assert.Equal(1, (await conversations.ListForUserAsync(late, Now, PageRequest.Create(1, 10), Ct)).Total);

        await eventChats.UpdateAsync(chat.Id, "Festa", Now, Ct);
        Assert.Equal(0, (await conversations.ListForUserAsync(late, Now, PageRequest.Create(1, 10), Ct)).Total);

        // The guest left, but wrote there: the account deletion still finds the chat.
        Assert.Equal([chat.Id], await eventChats.ListTouchedByAsync(guest, Ct));
        Assert.Empty(await conversations.ListIdsForUserAsync(late, Ct));
        Assert.Equal([chat.Id], await conversations.ListIdsForUserAsync(host, Ct));
        Assert.Equal(["key-" + eventId], await eventChats.EraseUserAsync(chat.Id, guest, Ct));
        var left = Assert.Single((await messages.ListAsync(chat.Id, 0, 10, Ct)).Items);
        Assert.Equal(("Commit", string.Empty), (left.Kind, left.SenderUserId));
        Assert.Empty(await eventChats.ListTouchedByAsync(guest, Ct));
    }

    private static async Task<(Conversation Chat, Device Anna, Device Bruno)> SeedChatAsync(ChatDbContext db)
    {
        var anna = Device.Create("anna-" + Guid.NewGuid(), [1], Now);
        var bruno = Device.Create("bruno-" + Guid.NewGuid(), [2], Now);
        var devices = new PostgresDeviceRepository(db);
        await devices.AddAsync(anna, Ct);
        await devices.AddAsync(bruno, Ct);
        var chat = Conversation.CreateDirect(anna.UserId, bruno.UserId, Now, TimeSpan.FromDays(30));
        Assert.True(await new PostgresConversationRepository(db).TryAddAsync(chat, [Participant.Create(chat.Id, anna.UserId, Now), Participant.Create(chat.Id, bruno.UserId, Now)], Ct));
        return (chat, anna, bruno);
    }

    [Fact]
    public async Task Export_HasTheUsersChatsAndSentMessages_WithoutTheEncryptedBytes()
    {
        RequireDocker();
        await using var db = NewContext();
        var now = new DateTimeOffset(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);
        var mine = Conversation.CreateDirect("me", "other", now, TimeSpan.FromDays(30));
        var theirs = Conversation.CreateDirect("x", "y", now, TimeSpan.FromDays(30));
        var myDevice = Device.Create("me", [1, 2], now);
        var otherDevice = Device.Create("other", [3, 4], now);
        db.Conversations.AddRange(mine, theirs);
        db.Participants.AddRange(Participant.Create(mine.Id, "me", now), Participant.Create(mine.Id, "other", now), Participant.Create(theirs.Id, "x", now));
        db.Devices.AddRange(myDevice, otherDevice);
        db.Messages.AddRange(
            MlsMessage.Create(mine.Id, myDevice, MessageKind.Application, 1, [9, 9, 9], now),
            MlsMessage.Create(mine.Id, otherDevice, MessageKind.Application, 1, [8, 8], now));
        await db.SaveChangesAsync(Ct);

        await db.Participants.Where(p => p.ConversationId == mine.Id).ExecuteUpdateAsync(s => s.SetProperty(p => p.LastReadAt, now), Ct);
        var preferences = new PostgresChatPreferenceRepository(db);
        await preferences.SaveAsync(ChatPreferences.Create("me", true, true, now), Ct);
        await preferences.SaveAsync(ChatPreferences.Create("me", false, true, now), Ct);

        var export = await new PostgresUserDataExportRepository(NewContext()).ExportAsync("me", Ct);

        Assert.Equal(mine.Id, Assert.Single(export.Conversations).Id);
        Assert.Equal(2, export.Participants.Count);
        Assert.All(export.Participants, HidesTheReadTimeOfOthers);
        Assert.False(export.Preferences!.ReadReceipts);
        var sent = Assert.Single(export.MessagesSent);
        Assert.Equal((mine.Id, MessageKind.Application), (sent.ConversationId, sent.Kind));
        Assert.Equal(myDevice.DeviceId, Assert.Single(export.Devices).DeviceId);
        Assert.DoesNotContain("Data", typeof(ExportedMessage).GetProperties().Select(PropertyName));
    }

    private static string PropertyName(System.Reflection.PropertyInfo property)
    {
        return property.Name;
    }

    private ChatDbContext NewContext()
    {
        var options = new DbContextOptionsBuilder<ChatDbContext>().UseNpgsql(_postgres!.GetConnectionString(), WithRetries).Options;
        return new ChatDbContext(options);
    }

    private void RequireDocker()
    {
        Assert.SkipWhen(_postgres is null, "Docker is not available.");
    }

    /// <summary>Like the Aspire integration in production: the retrying strategy refuses transactions opened outside it.</summary>
    private static void WithRetries(Npgsql.EntityFrameworkCore.PostgreSQL.Infrastructure.NpgsqlDbContextOptionsBuilder options)
    {
        ChatDbContext.ConfigureNpgsql(options);
        options.EnableRetryOnFailure();
    }

    private static void HidesTheReadTimeOfOthers(Participant participant)
    {
        Assert.Equal(participant.UserId == "me", participant.LastReadAt is not null);
    }
}
