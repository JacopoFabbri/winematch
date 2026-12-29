using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

/// <summary>Read receipts and "is typing": shown between two users only when both have them on.</summary>
public interface IChatPreferenceSubService
{
    Task<ChatPreferencesView> GetAsync(string userId, CancellationToken ct);

    /// <summary>Throws VALIDATION_FAILED (400) when a value is missing.</summary>
    Task<ChatPreferencesView> SaveAsync(string userId, SaveChatPreferencesRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Who may know that <paramref name="readerId"/> read: always the reader (their other pages), the others only if both sides share receipts.</summary>
    Task<IReadOnlyList<string>> ReadAudienceAsync(RequiredConversation chat, string readerId, CancellationToken ct);

    /// <summary>Who may know that <paramref name="userId"/> is typing, without the user; empty when nobody may.</summary>
    Task<IReadOnlyList<string>> TypingAudienceAsync(RequiredConversation chat, string userId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
