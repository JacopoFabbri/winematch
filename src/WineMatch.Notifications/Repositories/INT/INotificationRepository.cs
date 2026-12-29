using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Repositories.INT;

public interface INotificationRepository
{
    /// <summary>Inserts, or refreshes (new time, unread) the notification with the same user and group key. Returns the stored id.</summary>
    Task<Guid> UpsertAsync(Notification notification, CancellationToken ct);

    Task<(IReadOnlyList<Notification> Items, int Total)> ListAsync(string userId, PageRequest page, CancellationToken ct);

    Task<int> CountUnreadAsync(string userId, CancellationToken ct);

    /// <summary>No ids: all of the user's.</summary>
    Task MarkReadAsync(string userId, IReadOnlyList<Guid>? ids, DateTimeOffset now, CancellationToken ct);

    Task DeleteAsync(string userId, string groupKey, CancellationToken ct);

    /// <summary>Every notification about the post, of any user.</summary>
    Task DeletePostAsync(Guid postId, CancellationToken ct);

    Task DeleteEventAsync(Guid eventId, CancellationToken ct);

    /// <summary>The user's notifications and the ones where they are the actor.</summary>
    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
