using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.DependencyInjection;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;
using WineMatch.ServiceDefaults.Contracts;

namespace WineMatch.Notifications.Tests;

public sealed class NotificationsApiTests
{
    private const string Anna = "anna";
    private const string Bruno = "bruno";
    private const string Base = "internal/notifications/";

    private static CancellationToken Ct
    {
        get
        {
            return TestContext.Current.CancellationToken;
        }
    }

    [Fact]
    public async Task Preferences_WithNothingSaved_AreInAppOnly()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        var view = await client.GetFromJsonAsync<PreferencesView>(Base + "users/anna/preferences", Json.Options, Ct);

        Assert.Equal("it", view!.Language);
        Assert.False(view.HasEmail);
        Assert.Equal(0, view.PushSubscriptions);
        Assert.Equal(Enum.GetValues<NotificationType>().Length, view.Items.Count);
        Assert.All(view.Items, IsInAppOnly);
    }

    [Fact]
    public async Task Like_WithDefaults_IsInTheBellOnly_AndAnnounced()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));

        var page = await client.GetFromJsonAsync<NotificationPage>(Base + "users/anna", Json.Options, Ct);
        var item = Assert.Single(page!.Items);
        Assert.Equal("LikeReceived", item.Type);
        Assert.Equal(Bruno, item.ActorId);
        Assert.Equal(1, page.Unread);
        var created = Assert.Single(factory.Publisher.OfType<NotificationCreated>());
        Assert.Equal(item.Id, created.NotificationId);
        Assert.Empty(factory.Push.Sent);
        Assert.Empty(factory.Email.Sent);
    }

    [Fact]
    public async Task SameLikeTwice_IsOneNotification_AndTakingItBackRemovesIt()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));
        await client.PostAsJsonAsync(Base + "users/anna/read", new MarkReadRequest(null), Ct);
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));

        var unread = await client.GetFromJsonAsync<UnreadCount>(Base + "users/anna/unread-count", Json.Options, Ct);
        Assert.Equal(1, unread!.Count);
        Assert.Single(factory.Store.Notifications);

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INotifyService>().RetractAsync(NotifyRequest.LikeReceived(Anna, Bruno), Ct);
        }

        Assert.Empty(factory.Store.Notifications);
    }

    [Fact]
    public async Task PushAndEmailOn_SendEncryptedPush_AndEmailInTheUsersLanguage()
    {
        await using var factory = new NotificationsFactory();
        factory.Profiles.Add(Bruno, "Bruno");
        var client = factory.CreateClient();
        using var browser = new Browser();
        var save = new SavePreferencesRequest("de", "anna@example.com", [new TypePreference("ChatStarted", false, true, true)]);
        (await client.PutAsJsonAsync(Base + "users/anna/preferences", save, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync(Base + "users/anna/push-subscriptions", browser.Subscription, Ct)).EnsureSuccessStatusCode();
        var conversationId = Guid.NewGuid();

        await NotifyAsync(factory, NotifyRequest.ChatStarted(Anna, Bruno, conversationId));

        Assert.Empty(factory.Store.Notifications);
        var push = Assert.Single(factory.Push.Sent);
        Assert.Equal(browser.Endpoint, push.Subscription.Endpoint);
        Assert.StartsWith("vapid t=", push.Authorization, StringComparison.Ordinal);
        using var payload = JsonDocument.Parse(browser.Read(push.Message.Body));
        Assert.Equal("ChatStarted", payload.RootElement.GetProperty("type").GetString());
        Assert.Equal("Bruno", payload.RootElement.GetProperty("actorName").GetString());
        Assert.Equal($"https://winematch.test/chats/{conversationId}", payload.RootElement.GetProperty("url").GetString());
        var email = Assert.Single(factory.Email.Sent);
        Assert.Equal("anna@example.com", email.To);
        Assert.Equal("Bruno hat dir auf WineMatch geschrieben", email.Subject);
        Assert.Contains($"https://winematch.test/chats/{conversationId}", email.Body, StringComparison.Ordinal);
        Assert.Contains("https://winematch.test/notifications/settings", email.Body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task RemovedContent_SaysWhatItWas_AndNamesNobody_AndSurvivesTheDeletedPost()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        var postId = Guid.NewGuid();

        await NotifyAsync(factory, NotifyRequest.ContentRemoved(Anna, "Post", postId.ToString()));
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INotifyService>().PostRemovedAsync(postId, Ct);
        }

        var page = await client.GetFromJsonAsync<NotificationPage>(Base + "users/anna", Json.Options, Ct);
        var item = Assert.Single(page!.Items);
        Assert.Equal(("ContentRemoved", "Post", string.Empty), (item.Type, item.ContentType, item.ActorId));
        Assert.Null(item.PostId);
    }

    [Fact]
    public async Task UnknownActor_StillNotifies_AsSomeone()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        var save = new SavePreferencesRequest("en", "anna@example.com", [new TypePreference("LikeReceived", true, false, true)]);
        (await client.PutAsJsonAsync(Base + "users/anna/preferences", save, Ct)).EnsureSuccessStatusCode();

        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, "ghost"));

        Assert.Equal("Someone likes your card", Assert.Single(factory.Email.Sent).Subject);
        Assert.Single(factory.Store.Notifications);
    }

    [Fact]
    public async Task PushServiceSaysGone_DeletesTheSubscription()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        using var browser = new Browser();
        var save = new SavePreferencesRequest(null, null, [new TypePreference("LikeReceived", true, true, false)]);
        (await client.PutAsJsonAsync(Base + "users/anna/preferences", save, Ct)).EnsureSuccessStatusCode();
        (await client.PostAsJsonAsync(Base + "users/anna/push-subscriptions", browser.Subscription, Ct)).EnsureSuccessStatusCode();
        factory.Push.Answer = PushDelivery.Gone;

        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));

        Assert.Single(factory.Push.Sent);
        Assert.Empty(factory.Store.Subscriptions);
    }

    [Fact]
    public async Task SameBrowser_SubscribedByAnotherAccount_MovesToIt_AndUnsubscribeRemovesIt()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        using var browser = new Browser();

        await client.PostAsJsonAsync(Base + "users/anna/push-subscriptions", browser.Subscription, Ct);
        await client.PostAsJsonAsync(Base + "users/bruno/push-subscriptions", browser.Subscription, Ct);

        Assert.Equal(Bruno, Assert.Single(factory.Store.Subscriptions).UserId);
        (await client.PostAsJsonAsync(Base + "users/bruno/push-subscriptions/remove", new UnsubscribeRequest(browser.Endpoint), Ct)).EnsureSuccessStatusCode();
        Assert.Empty(factory.Store.Subscriptions);
    }

    [Fact]
    public async Task InvalidPreferences_AreRejectedPerField()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        var response = await client.PutAsJsonAsync(Base + "users/anna/preferences", new SavePreferencesRequest("xx", "not-an-email", [new TypePreference("Nope", true, true, true)]), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(Ct);
        Assert.Equal("VALIDATION_FAILED", body.GetProperty("code").GetString());
        var keys = body.GetProperty("problems").EnumerateArray().Select(KeyOf).ToList();
        Assert.Equal(["language", "email", "items"], keys);
    }

    [Fact]
    public async Task InvalidSubscription_IsRejected()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync(Base + "users/anna/push-subscriptions", new SubscribeRequest("http://push.example.com/x", new byte[65], new byte[3]), Ct);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("VALIDATION_FAILED", await ProblemReader.CodeAsync(response));
        Assert.Empty(factory.Store.Subscriptions);
    }

    [Fact]
    public async Task PushKey_IsCreatedOnce()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();

        var first = await client.GetFromJsonAsync<PushKeyView>(Base + "push-key", Json.Options, Ct);
        var second = await client.GetFromJsonAsync<PushKeyView>(Base + "push-key", Json.Options, Ct);

        Assert.Equal(first!.PublicKey, second!.PublicKey);
        Assert.Equal(87, first.PublicKey.Length);
    }

    [Fact]
    public async Task MarkRead_ById_LeavesTheOthersUnread()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, "carla"));
        var first = factory.Store.Notifications[0].Id;

        (await client.PostAsJsonAsync(Base + "users/anna/read", new MarkReadRequest([first]), Ct)).EnsureSuccessStatusCode();

        var unread = await client.GetFromJsonAsync<UnreadCount>(Base + "users/anna/unread-count", Json.Options, Ct);
        Assert.Equal(1, unread!.Count);
    }

    [Fact]
    public async Task RemovedChat_TakesItsNotificationsAway()
    {
        await using var factory = new NotificationsFactory();
        var conversationId = Guid.NewGuid();
        await NotifyAsync(factory, NotifyRequest.ChatStarted(Anna, Bruno, conversationId));
        await NotifyAsync(factory, NotifyRequest.ChatBecamePermanent(Bruno, Anna, conversationId));
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));

        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INotifyService>().ConversationRemovedAsync(conversationId, [Anna, Bruno], Ct);
        }

        Assert.Equal(NotificationType.LikeReceived, Assert.Single(factory.Store.Notifications).Type);
    }

    [Fact]
    public async Task PostNotifications_AreOnePerPersonAndPost_AndADeletedPostTakesThemAway()
    {
        await using var factory = new NotificationsFactory();
        var post = Guid.NewGuid();
        var other = Guid.NewGuid();
        await NotifyAsync(factory, NotifyRequest.PostCommented(Anna, Bruno, post));
        await NotifyAsync(factory, NotifyRequest.PostCommented(Anna, Bruno, post));
        await NotifyAsync(factory, NotifyRequest.PostLiked(Anna, Bruno, post));
        await NotifyAsync(factory, NotifyRequest.PostTagged(Bruno, Anna, post));
        await NotifyAsync(factory, NotifyRequest.PostLiked(Anna, Bruno, other));
        await NotifyAsync(factory, NotifyRequest.FollowRequested(Anna, Bruno));

        var before = factory.Store.Notifications.Count;
        using (var scope = factory.Services.CreateScope())
        {
            var notify = scope.ServiceProvider.GetRequiredService<INotifyService>();
            await notify.RetractAsync(NotifyRequest.FollowRequested(Anna, Bruno), Ct);
            await notify.RetractAsync(NotifyRequest.PostTagged(Bruno, Anna, post), Ct);
            Assert.DoesNotContain(factory.Store.Notifications, n => n.Type == NotificationType.PostTagged);
            await notify.PostRemovedAsync(post, Ct);
        }

        Assert.Equal(5, before);
        Assert.Equal(other, Assert.Single(factory.Store.Notifications).PostId);
        Assert.Equal("/posts/" + post, NotifyRequest.PostTagged(Bruno, Anna, post).Path);
        Assert.Equal("/follows/requests", NotifyRequest.FollowRequested(Anna, Bruno).Path);
    }

    [Fact]
    public async Task EventNotifications_AreOnePerPersonAndEvent_OpenTheEvent_AndADeletedEventTakesThemAway()
    {
        await using var factory = new NotificationsFactory();
        var item = Guid.NewGuid();
        var other = Guid.NewGuid();
        await NotifyAsync(factory, NotifyRequest.EventAnswered(Anna, Bruno, item));
        await NotifyAsync(factory, NotifyRequest.EventAnswered(Anna, Bruno, item));
        await NotifyAsync(factory, NotifyRequest.EventCommented(Anna, Bruno, item));
        await NotifyAsync(factory, NotifyRequest.EventInvited(Bruno, Anna, item));
        await NotifyAsync(factory, NotifyRequest.EventInvited(Bruno, Anna, other));

        var before = factory.Store.Notifications.Count;
        using (var scope = factory.Services.CreateScope())
        {
            await scope.ServiceProvider.GetRequiredService<INotifyService>().EventRemovedAsync(item, Ct);
        }

        Assert.Equal(4, before);
        Assert.Equal(other, Assert.Single(factory.Store.Notifications).EventId);
        Assert.Equal("/events/" + item, NotifyRequest.EventInvited(Bruno, Anna, item).Path);
    }

    [Fact]
    public async Task DeleteUserData_RemovesTheirs_AndWhereTheyAreTheActor()
    {
        await using var factory = new NotificationsFactory();
        var client = factory.CreateClient();
        using var browser = new Browser();
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));
        await NotifyAsync(factory, NotifyRequest.LikeReceived(Bruno, Anna));
        await client.PutAsJsonAsync(Base + "users/anna/preferences", new SavePreferencesRequest("en", null, null), Ct);
        await client.PostAsJsonAsync(Base + "users/anna/push-subscriptions", browser.Subscription, Ct);

        var response = await client.DeleteAsync(Base + "users/anna/data", Ct);
        var deletion = await response.Content.ReadFromJsonAsync<UserDataDeletion>(Json.Options, Ct);

        Assert.Equal(new UserDataDeletion(2, Enum.GetValues<NotificationType>().Length + 1, 1), deletion);
        Assert.Empty(factory.Store.Notifications);
    }

    [Fact]
    public async Task BrokerDown_TheNotificationIsStillSaved()
    {
        await using var factory = new NotificationsFactory();
        factory.Publisher.Fail = true;

        await NotifyAsync(factory, NotifyRequest.LikeReceived(Anna, Bruno));

        Assert.Single(factory.Store.Notifications);
    }

    private static async Task NotifyAsync(NotificationsFactory factory, NotifyRequest request)
    {
        using var scope = factory.Services.CreateScope();
        await scope.ServiceProvider.GetRequiredService<INotifyService>().NotifyAsync(request, Ct);
    }

    private static void IsInAppOnly(TypePreference preference)
    {
        Assert.True(preference.InApp);
        Assert.False(preference.Push);
        Assert.False(preference.Email);
    }

    private static string? KeyOf(JsonElement problem)
    {
        return problem.GetProperty("key").GetString();
    }
}
