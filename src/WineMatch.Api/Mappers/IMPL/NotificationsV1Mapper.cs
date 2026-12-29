using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.IMPL;

public sealed class NotificationsV1Mapper : INotificationsV1Mapper
{
    public NotificationPageResult ToPage(NotificationPageDto page, IReadOnlyDictionary<string, string> names)
    {
        List<NotificationResult> items = [];
        foreach (var n in page.Items)
        {
            items.Add(new NotificationResult(n.Id, n.Type, n.ActorId, names.GetValueOrDefault(n.ActorId), n.ConversationId, n.PostId, n.CreatedAt, n.ReadAt, n.EventId, n.ContentType));
        }

        return new NotificationPageResult(items, page.Page, page.PageSize, page.Total, page.Unread);
    }

    public UnreadCountResult ToUnread(UnreadCountDto count)
    {
        return new UnreadCountResult(count.Count);
    }

    public MarkNotificationsReadDto ToMarkRead(MarkNotificationsReadV1Request request)
    {
        return new MarkNotificationsReadDto(request.Ids);
    }

    public NotificationPreferencesResult ToPreferences(NotificationPreferencesDto preferences)
    {
        return new NotificationPreferencesResult(preferences.Language, preferences.HasEmail, preferences.PushSubscriptions, preferences.Items.Select(ToChannels).ToList());
    }

    public SaveNotificationPreferencesDto ToSave(SaveNotificationPreferencesV1Request request, string? email)
    {
        return new SaveNotificationPreferencesDto(request.Language, email, request.Items?.Select(ToChannel).ToList());
    }

    public PushKeyResult ToPushKey(PushKeyDto key)
    {
        return new PushKeyResult(key.PublicKey);
    }

    public PushSubscriptionDto ToSubscription(PushSubscriptionV1Request request)
    {
        return new PushSubscriptionDto(request.Endpoint, request.P256dh, request.Auth);
    }

    public PushUnsubscribeDto ToUnsubscribe(PushUnsubscribeV1Request request)
    {
        return new PushUnsubscribeDto(request.Endpoint);
    }

    private static NotificationChannelsResult ToChannels(ChannelPreferenceDto preference)
    {
        return new NotificationChannelsResult(preference.Type, preference.InApp, preference.Push, preference.Email);
    }

    private static ChannelPreferenceDto ToChannel(NotificationChannelsV1Request request)
    {
        return new ChannelPreferenceDto(request.Type, request.InApp, request.Push, request.Email);
    }
}
