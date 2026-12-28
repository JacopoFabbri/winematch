using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Mappers.INT;

/// <summary>Between the Notifications service models and the public v1 DTOs.</summary>
public interface INotificationsV1Mapper
{
    NotificationPageResult ToPage(NotificationPageDto page, IReadOnlyDictionary<string, string> names);

    UnreadCountResult ToUnread(UnreadCountDto count);

    MarkNotificationsReadDto ToMarkRead(MarkNotificationsReadV1Request request);

    NotificationPreferencesResult ToPreferences(NotificationPreferencesDto preferences);

    /// <summary><paramref name="email"/>: the account's address, from the session.</summary>
    SaveNotificationPreferencesDto ToSave(SaveNotificationPreferencesV1Request request, string? email);

    PushKeyResult ToPushKey(PushKeyDto key);

    PushSubscriptionDto ToSubscription(PushSubscriptionV1Request request);

    PushUnsubscribeDto ToUnsubscribe(PushUnsubscribeV1Request request);
}
