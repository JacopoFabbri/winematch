namespace WineMatch.Notifications.Models;

/// <summary>Language of the emails and push texts, and the address the emails go to (from the account).</summary>
public sealed record NotificationSettings
{
    public required string UserId { get; init; }

    public required string Language { get; init; }

    public string? Email { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public static NotificationSettings Create(string userId, string language, string? email, DateTimeOffset now)
    {
        return new() { UserId = userId, Language = language, Email = email, UpdatedAt = now };
    }

    public static NotificationSettings DefaultFor(string userId)
    {
        return new() { UserId = userId, Language = NotificationLimits.DefaultLanguage, UpdatedAt = DateTimeOffset.MinValue };
    }
}
