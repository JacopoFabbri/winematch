using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.Services.IMPL;

public sealed class ChatPreferenceService : IChatPreferenceService
{
    private readonly IChatPreferenceSubService _preferences;
    private readonly TimeProvider _time;

    public ChatPreferenceService(IChatPreferenceSubService preferences, TimeProvider time)
    {
        _preferences = preferences;
        _time = time;
    }

    public Task<ChatPreferencesView> GetAsync(string userId, CancellationToken ct)
    {
        return _preferences.GetAsync(userId, ct);
    }

    public Task<ChatPreferencesView> SaveAsync(string userId, SaveChatPreferencesRequest request, CancellationToken ct)
    {
        return _preferences.SaveAsync(userId, request, _time.GetUtcNow(), ct);
    }
}
