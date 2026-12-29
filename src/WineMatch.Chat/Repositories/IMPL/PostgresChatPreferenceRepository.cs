using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresChatPreferenceRepository : IChatPreferenceRepository
{
    private readonly ChatDbContext _db;

    public PostgresChatPreferenceRepository(ChatDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<ChatPreferences>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        var ids = userIds.ToArray();
        return await _db.Preferences.AsNoTracking().Where(p => ids.Contains(p.UserId)).ToListAsync(ct);
    }

    public Task SaveAsync(ChatPreferences preferences, CancellationToken ct)
    {
        return _db.UpsertAsync(
            preferences,
            token => _db.Preferences
                .Where(p => p.UserId == preferences.UserId)
                .ExecuteUpdateAsync(
                    s => s.SetProperty(p => p.ReadReceipts, preferences.ReadReceipts)
                        .SetProperty(p => p.TypingIndicators, preferences.TypingIndicators)
                        .SetProperty(p => p.UpdatedAt, preferences.UpdatedAt),
                    token),
            ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _db.Preferences.Where(p => p.UserId == userId).ExecuteDeleteAsync(ct);
    }
}
