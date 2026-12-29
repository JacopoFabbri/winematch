using WineMatch.Chat.Models;

namespace WineMatch.Chat.Services.INT;

public interface IChatPreferenceService
{
    Task<ChatPreferencesView> GetAsync(string userId, CancellationToken ct);

    Task<ChatPreferencesView> SaveAsync(string userId, SaveChatPreferencesRequest request, CancellationToken ct);
}
