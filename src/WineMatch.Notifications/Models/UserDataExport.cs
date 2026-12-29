namespace WineMatch.Notifications.Models;

/// <summary>
/// Everything this service keeps about a user, for the copy of the data the user can download (GDPR portability):
/// The notifications of the user, the channel preferences, the email settings and the browsers registered for push (without their keys).
/// </summary>
public sealed record UserDataExport(
    IReadOnlyList<Notification> Notifications,
    IReadOnlyList<NotificationPreference> Preferences,
    NotificationSettings? Settings,
    IReadOnlyList<ExportedPushSubscription> PushSubscriptions);
