namespace WineMatch.Notifications.Models;

public enum PushDelivery
{
    Delivered,

    /// <summary>The subscription no longer exists (404/410): it is deleted.</summary>
    Gone,

    Failed,
}
