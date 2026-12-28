using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.ServiceDefaults.Security;

namespace WineMatch.Api.Controllers;

/// <summary>The bell, the channels chosen per notification type and the browsers subscribed to push.</summary>
[ApiController]
[Route("api/v1/notifications")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class NotificationsController : V1ControllerBase
{
    private readonly INotificationViewService _view;
    private readonly INotificationsClient _notifications;
    private readonly INotificationsV1Mapper _mapper;

    public NotificationsController(INotificationViewService view, INotificationsClient notifications, INotificationsV1Mapper mapper)
    {
        _view = view;
        _notifications = notifications;
        _mapper = mapper;
    }

    [HttpGet]
    public Task<NotificationPageResult> List([FromQuery] int? page, [FromQuery] int? pageSize, CancellationToken ct)
    {
        return _view.ListAsync(CurrentUserId, page, pageSize, ct);
    }

    [HttpGet("unread-count")]
    public async Task<UnreadCountResult> CountUnread(CancellationToken ct)
    {
        return _mapper.ToUnread(await _notifications.CountUnreadAsync(CurrentUserId, ct));
    }

    [HttpPost("read")]
    public async Task<IActionResult> MarkRead(MarkNotificationsReadV1Request request, CancellationToken ct)
    {
        await _notifications.MarkReadAsync(CurrentUserId, _mapper.ToMarkRead(request), ct);
        return NoContent();
    }

    [HttpGet("preferences")]
    public async Task<NotificationPreferencesResult> GetPreferences(CancellationToken ct)
    {
        return _mapper.ToPreferences(await _notifications.GetPreferencesAsync(CurrentUserId, ct));
    }

    /// <summary>The emails go to the account's address, taken from the session at every save.</summary>
    [HttpPut("preferences")]
    public async Task<NotificationPreferencesResult> SavePreferences(SaveNotificationPreferencesV1Request request, CancellationToken ct)
    {
        await _notifications.SavePreferencesAsync(CurrentUserId, _mapper.ToSave(request, User.FindFirstValue(WineMatchClaims.Email)), ct);
        return _mapper.ToPreferences(await _notifications.GetPreferencesAsync(CurrentUserId, ct));
    }

    [HttpGet("push-key")]
    public async Task<PushKeyResult> GetPushKey(CancellationToken ct)
    {
        return _mapper.ToPushKey(await _notifications.GetPushKeyAsync(ct));
    }

    [HttpPost("push-subscriptions")]
    public async Task<IActionResult> Subscribe(PushSubscriptionV1Request request, CancellationToken ct)
    {
        await _notifications.SubscribeAsync(CurrentUserId, _mapper.ToSubscription(request), ct);
        return NoContent();
    }

    [HttpPost("push-subscriptions/remove")]
    public async Task<IActionResult> Unsubscribe(PushUnsubscribeV1Request request, CancellationToken ct)
    {
        await _notifications.UnsubscribeAsync(CurrentUserId, _mapper.ToUnsubscribe(request), ct);
        return NoContent();
    }
}
