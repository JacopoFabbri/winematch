using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Clients.INT;

/// <summary>Sends an encrypted message to the push service of a browser subscription.</summary>
public interface IWebPushClient
{
    Task<PushDelivery> SendAsync(PushSubscription subscription, WebPushMessage message, string authorization, TimeSpan timeToLive, CancellationToken ct);
}
