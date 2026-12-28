namespace WineMatch.Notifications.Models;

/// <summary>The channels of one notification type. Without a saved row: in app on, push and email off.</summary>
public sealed record TypePreference(string Type, bool InApp, bool Push, bool Email)
{
    public static TypePreference DefaultFor(NotificationType type)
    {
        return new TypePreference(type.ToString(), true, false, false);
    }
}
