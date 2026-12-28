using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Repositories.INT;

public interface IPreferenceRepository
{
    Task<IReadOnlyList<NotificationPreference>> ListAsync(string userId, CancellationToken ct);

    Task<NotificationSettings?> GetSettingsAsync(string userId, CancellationToken ct);

    /// <summary>Replaces the settings and the preferences of the user.</summary>
    Task SaveAsync(NotificationSettings settings, IReadOnlyList<NotificationPreference> preferences, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
