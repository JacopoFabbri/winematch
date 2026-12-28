using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Services.INT;

/// <summary>The notifications of the caller with the names of who caused them (Notifications + Profiles).</summary>
public interface INotificationViewService
{
    Task<NotificationPageResult> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);
}
