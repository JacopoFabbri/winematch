using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.Services.IMPL;

public sealed class ChatMaintenanceService : IChatMaintenanceService
{
    private const int ExpiredBatchSize = 100;

    private readonly IConversationSubService _conversations;
    private readonly IDeviceSubService _devices;
    private readonly IChatEventsSubService _events;
    private readonly IChatPreferenceSubService _preferences;
    private readonly TimeProvider _time;

    public ChatMaintenanceService(IConversationSubService conversations, IDeviceSubService devices, IChatEventsSubService events, IChatPreferenceSubService preferences, TimeProvider time)
    {
        _conversations = conversations;
        _devices = devices;
        _events = events;
        _preferences = preferences;
        _time = time;
    }

    public async Task<int> DeleteExpiredAsync(CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var deleted = 0;
        IReadOnlyList<Guid> batch;
        do
        {
            batch = await _conversations.ListExpiredAsync(now, ExpiredBatchSize, ct);
            foreach (var conversationId in batch)
            {
                var removed = await _conversations.DeleteAsync(conversationId, ct);
                if (removed is not null)
                {
                    deleted++;
                    await _events.RemovedAsync(removed, now, ct);
                }
            }
        }
        while (batch.Count == ExpiredBatchSize);

        return deleted;
    }

    public async Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var conversations = 0;
        foreach (var conversationId in await _conversations.ListIdsForUserAsync(userId, ct))
        {
            var removed = await _conversations.DeleteAsync(conversationId, ct);
            if (removed is not null)
            {
                conversations++;
                await _events.RemovedAsync(removed, now, ct);
            }
        }

        var (devices, keyPackages) = await _devices.DeleteUserAsync(userId, ct);
        var preferences = await _preferences.DeleteUserAsync(userId, ct);
        return new UserDataDeletion(devices, keyPackages, conversations, preferences);
    }
}
