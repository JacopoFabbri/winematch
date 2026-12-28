namespace WineMatch.Notifications.SubServices.INT;

/// <summary>Publishes <c>NotificationCreated</c> for the open pages; a broker failure is only logged.</summary>
public interface INotificationEventsSubService
{
    Task CreatedAsync(string userId, Guid notificationId, string type, DateTimeOffset now, CancellationToken ct);
}
