using Microsoft.AspNetCore.Mvc;
using WineMatch.Notifications.Models;
using WineMatch.Notifications.Services.INT;

namespace WineMatch.Notifications.Controllers;

/// <summary>The notifications of a user, their channels and their browsers. Called by the gateway only.</summary>
[ApiController]
[Route("internal/notifications")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalNotificationsController : ControllerBase
{
    private readonly INotificationService _notifications;

    public InternalNotificationsController(INotificationService notifications)
    {
        _notifications = notifications;
    }

    [HttpGet("users/{userId}")]
    public Task<NotificationPage> List(string userId, [FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _notifications.ListAsync(userId, PageRequest.Create(page, pageSize), ct);
    }

    [HttpGet("users/{userId}/unread-count")]
    public Task<UnreadCount> CountUnread(string userId, CancellationToken ct)
    {
        return _notifications.CountUnreadAsync(userId, ct);
    }

    [HttpPost("users/{userId}/read")]
    public async Task<NoContentResult> MarkRead(string userId, MarkReadRequest request, CancellationToken ct)
    {
        await _notifications.MarkReadAsync(userId, request, ct);
        return NoContent();
    }

    [HttpGet("users/{userId}/preferences")]
    public Task<PreferencesView> GetPreferences(string userId, CancellationToken ct)
    {
        return _notifications.GetPreferencesAsync(userId, ct);
    }

    [HttpPut("users/{userId}/preferences")]
    public async Task<NoContentResult> SavePreferences(string userId, SavePreferencesRequest request, CancellationToken ct)
    {
        await _notifications.SavePreferencesAsync(userId, request, ct);
        return NoContent();
    }

    [HttpPost("users/{userId}/push-subscriptions")]
    public async Task<NoContentResult> Subscribe(string userId, SubscribeRequest request, CancellationToken ct)
    {
        await _notifications.SubscribeAsync(userId, request, ct);
        return NoContent();
    }

    [HttpPost("users/{userId}/push-subscriptions/remove")]
    public async Task<NoContentResult> Unsubscribe(string userId, UnsubscribeRequest request, CancellationToken ct)
    {
        await _notifications.UnsubscribeAsync(userId, request, ct);
        return NoContent();
    }

    [HttpDelete("users/{userId}/data")]
    public Task<UserDataDeletion> DeleteUserData(string userId, CancellationToken ct)
    {
        return _notifications.DeleteUserDataAsync(userId, ct);
    }

    [HttpGet("push-key")]
    public Task<PushKeyView> GetPushKey(CancellationToken ct)
    {
        return _notifications.GetPushKeyAsync(ct);
    }
}
