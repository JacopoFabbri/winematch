using System.Collections.Concurrent;
using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.Models;

namespace WineMatch.Notifications.Tests.Fakes;

/// <summary>Keeps what would go to the push services; <see cref="Answer"/> is the push service's reply.</summary>
public sealed class FakeWebPushClient : IWebPushClient
{
    public ConcurrentQueue<(PushSubscription Subscription, WebPushMessage Message, string Authorization)> Sent { get; } = new();

    public PushDelivery Answer { get; set; } = PushDelivery.Delivered;

    public Task<PushDelivery> SendAsync(PushSubscription subscription, WebPushMessage message, string authorization, TimeSpan timeToLive, CancellationToken ct)
    {
        Sent.Enqueue((subscription, message, authorization));
        return Task.FromResult(Answer);
    }
}
