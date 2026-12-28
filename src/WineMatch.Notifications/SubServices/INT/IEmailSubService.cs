using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.SubServices.INT;

public interface IEmailSubService
{
    /// <summary>Writes and sends the email in the user's language; returns false when it was not sent (no address, no server, failure logged).</summary>
    Task<bool> SendAsync(NotificationSettings settings, NotifyRequest request, string? actorName, CancellationToken ct);
}
