using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.SubServices.INT;

public interface INotificationStoreSubService
{
    Task<Guid> SaveAsync(NotifyRequest request, DateTimeOffset now, CancellationToken ct);

    Task<NotificationPage> ListAsync(string userId, PageRequest page, CancellationToken ct);

    Task<int> CountUnreadAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c> with too many ids.</summary>
    Task MarkReadAsync(string userId, MarkReadRequest request, DateTimeOffset now, CancellationToken ct);

    Task RemoveAsync(NotifyRequest request, CancellationToken ct);

    /// <summary>The chat notifications of a deleted conversation, for every participant.</summary>
    Task RemoveConversationAsync(Guid conversationId, IReadOnlyList<string> participantIds, CancellationToken ct);

    Task RemovePostAsync(Guid postId, CancellationToken ct);

    Task RemoveEventAsync(Guid eventId, CancellationToken ct);

    Task<int> DeleteUserAsync(string userId, CancellationToken ct);
}
