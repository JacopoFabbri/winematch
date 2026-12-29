using System.Collections.Concurrent;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Tests.Fakes;

public sealed class InMemoryChatPreferenceRepository : IChatPreferenceRepository
{
    private readonly ConcurrentDictionary<string, ChatPreferences> _preferences = new(StringComparer.Ordinal);

    public Task<IReadOnlyList<ChatPreferences>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<ChatPreferences>>(_preferences.Values.Where(p => userIds.Contains(p.UserId)).ToList());
    }

    public Task SaveAsync(ChatPreferences preferences, CancellationToken ct)
    {
        _preferences[preferences.UserId] = preferences;
        return Task.CompletedTask;
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(_preferences.TryRemove(userId, out _) ? 1 : 0);
    }
}
