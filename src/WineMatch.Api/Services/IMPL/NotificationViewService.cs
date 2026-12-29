using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.Notifications;
using WineMatch.Api.Models.V1;
using WineMatch.Api.Services.INT;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.Services.IMPL;

public sealed class NotificationViewService : INotificationViewService
{
    private readonly INotificationsClient _notifications;
    private readonly IDisplayNameSubService _names;
    private readonly INotificationsV1Mapper _mapper;

    public NotificationViewService(INotificationsClient notifications, IDisplayNameSubService names, INotificationsV1Mapper mapper)
    {
        _notifications = notifications;
        _names = names;
        _mapper = mapper;
    }

    public async Task<NotificationPageResult> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var notifications = await _notifications.ListAsync(userId, page, pageSize, ct);
        var names = await _names.GetAsync(notifications.Items.Select(ActorIdOf).Where(IsSomeone).ToList(), ct);
        return _mapper.ToPage(notifications, names);
    }

    private static string ActorIdOf(NotificationDto notification)
    {
        return notification.ActorId;
    }

    /// <summary>Empty: WineMatch itself speaks (removed content).</summary>
    private static bool IsSomeone(string actorId)
    {
        return actorId.Length > 0;
    }
}
