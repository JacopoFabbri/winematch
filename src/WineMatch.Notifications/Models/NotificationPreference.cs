namespace WineMatch.Notifications.Models;

public sealed record NotificationPreference
{
    public required string UserId { get; init; }

    public required NotificationType Type { get; init; }

    public required bool InApp { get; init; }

    public required bool Push { get; init; }

    public required bool Email { get; init; }

    public static NotificationPreference Create(string userId, NotificationType type, TypePreference preference)
    {
        return new() { UserId = userId, Type = type, InApp = preference.InApp, Push = preference.Push, Email = preference.Email };
    }

    public TypePreference ToPreference()
    {
        return new TypePreference(Type.ToString(), InApp, Push, Email);
    }
}
