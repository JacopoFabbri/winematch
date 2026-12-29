using WineMatch.Notifications.Models;
using WineMatch.Notifications.Repositories.INT;
using WineMatch.Notifications.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed class NotificationStoreSubService : INotificationStoreSubService
{
    private readonly INotificationRepository _notifications;

    public NotificationStoreSubService(INotificationRepository notifications)
    {
        _notifications = notifications;
    }

    public Task<Guid> SaveAsync(NotifyRequest request, DateTimeOffset now, CancellationToken ct)
    {
        return _notifications.UpsertAsync(Notification.Create(request, now), ct);
    }

    public async Task<NotificationPage> ListAsync(string userId, PageRequest page, CancellationToken ct)
    {
        var (items, total) = await _notifications.ListAsync(userId, page, ct);
        var unread = await _notifications.CountUnreadAsync(userId, ct);
        return new NotificationPage(items.Select(Notification.ToView).ToList(), page.Page, page.PageSize, total, unread);
    }

    public Task<int> CountUnreadAsync(string userId, CancellationToken ct)
    {
        return _notifications.CountUnreadAsync(userId, ct);
    }

    public Task MarkReadAsync(string userId, MarkReadRequest request, DateTimeOffset now, CancellationToken ct)
    {
        if (request.Ids is { Count: > NotificationLimits.MaxReadIds })
        {
            throw new WineMatchException(
                ErrorCodes.ValidationFailed,
                "Too many notification ids.",
                extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create("ids", FieldErrorCodes.OutOfRange) } });
        }

        return _notifications.MarkReadAsync(userId, request.Ids, now, ct);
    }

    public Task RemoveAsync(NotifyRequest request, CancellationToken ct)
    {
        return _notifications.DeleteAsync(request.UserId, request.GroupKey, ct);
    }

    public async Task RemoveConversationAsync(Guid conversationId, IReadOnlyList<string> participantIds, CancellationToken ct)
    {
        foreach (var userId in participantIds)
        {
            // The group key of a chat notification depends only on type and conversation, not on the actor.
            await _notifications.DeleteAsync(userId, NotifyRequest.ChatStarted(userId, userId, conversationId).GroupKey, ct);
            await _notifications.DeleteAsync(userId, NotifyRequest.ChatBecamePermanent(userId, userId, conversationId).GroupKey, ct);
        }
    }

    public Task RemovePostAsync(Guid postId, CancellationToken ct)
    {
        return _notifications.DeletePostAsync(postId, ct);
    }

    public Task RemoveEventAsync(Guid eventId, CancellationToken ct)
    {
        return _notifications.DeleteEventAsync(eventId, ct);
    }

    public Task<int> DeleteUserAsync(string userId, CancellationToken ct)
    {
        return _notifications.DeleteUserAsync(userId, ct);
    }
}
