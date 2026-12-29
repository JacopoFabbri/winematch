using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Services.INT;

/// <summary>Turns the events of the other services into notifications on the channels the user turned on.</summary>
public interface INotifyService
{
    Task NotifyAsync(NotifyRequest request, CancellationToken ct);

    /// <summary>The subject went away (a like taken back): the notification is removed.</summary>
    Task RetractAsync(NotifyRequest request, CancellationToken ct);

    Task ConversationRemovedAsync(Guid conversationId, IReadOnlyList<string> participantIds, CancellationToken ct);

    /// <summary>A deleted post takes its notifications (tags, likes, comments) with it.</summary>
    Task PostRemovedAsync(Guid postId, CancellationToken ct);

    /// <summary>A deleted event takes its notifications with it.</summary>
    Task EventRemovedAsync(Guid eventId, CancellationToken ct);
}
