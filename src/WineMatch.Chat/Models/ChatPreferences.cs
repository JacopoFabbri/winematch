namespace WineMatch.Chat.Models;

/// <summary>
/// What a user lets the others see about their reading and writing. Both on without a saved row. They work both ways,
/// as in the other messengers: who turns one off does not see it from the others either.
/// </summary>
public sealed record ChatPreferences
{
    public required string UserId { get; init; }

    public required bool ReadReceipts { get; init; }

    public required bool TypingIndicators { get; init; }

    public required DateTimeOffset UpdatedAt { get; init; }

    public static ChatPreferences Create(string userId, bool readReceipts, bool typingIndicators, DateTimeOffset now)
    {
        return new() { UserId = userId, ReadReceipts = readReceipts, TypingIndicators = typingIndicators, UpdatedAt = now };
    }

    public static ChatPreferencesView ToView(ChatPreferences? preferences)
    {
        return preferences is null ? new ChatPreferencesView(true, true) : new ChatPreferencesView(preferences.ReadReceipts, preferences.TypingIndicators);
    }

    public static bool HidesReadReceipts(ChatPreferences preferences)
    {
        return !preferences.ReadReceipts;
    }

    public static bool HidesTyping(ChatPreferences preferences)
    {
        return !preferences.TypingIndicators;
    }

    public static string UserIdOf(ChatPreferences preferences)
    {
        return preferences.UserId;
    }
}
