using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.SubServices.INT;

public interface IPreferenceSubService
{
    /// <summary>Every type, with the defaults (in app on, push and email off) where nothing is saved.</summary>
    Task<IReadOnlyList<TypePreference>> ListAsync(string userId, CancellationToken ct);

    Task<TypePreference> GetAsync(string userId, NotificationType type, CancellationToken ct);

    Task<NotificationSettings> GetSettingsAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>. Types left out keep their current channels.</summary>
    Task SaveAsync(string userId, SavePreferencesRequest request, DateTimeOffset now, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
