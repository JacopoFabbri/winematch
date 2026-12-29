using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IChatPreferenceRepository
{
    /// <summary>The saved ones; a user without a row has everything on.</summary>
    Task<IReadOnlyList<ChatPreferences>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct);

    Task SaveAsync(ChatPreferences preferences, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
