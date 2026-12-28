using Microsoft.Extensions.Options;
using WineMatch.Api.Models.Live;
using WineMatch.Api.Options;
using WineMatch.Api.SubServices.INT;

namespace WineMatch.Api.SubServices.IMPL;

public sealed class LiveHubSubService : ILiveHubSubService
{
    private readonly Lock _lock = new();
    private readonly Dictionary<string, List<LiveSubscription>> _pages = new(StringComparer.Ordinal);
    private readonly IOptions<LiveEventsOptions> _options;

    public LiveHubSubService(IOptions<LiveEventsOptions> options)
    {
        _options = options;
    }

    public LiveSubscription? TrySubscribe(string userId)
    {
        var options = _options.Value;
        lock (_lock)
        {
            if (!_pages.TryGetValue(userId, out var pages))
            {
                pages = [];
                _pages[userId] = pages;
            }

            if (pages.Count >= options.MaxConnectionsPerUser)
            {
                return null;
            }

            var subscription = new LiveSubscription(userId, options.BufferSize, Remove);
            pages.Add(subscription);
            return subscription;
        }
    }

    public void Publish(IEnumerable<string> userIds, LiveEvent liveEvent)
    {
        List<LiveSubscription> targets = [];
        lock (_lock)
        {
            foreach (var userId in userIds)
            {
                if (_pages.TryGetValue(userId, out var pages))
                {
                    targets.AddRange(pages);
                }
            }
        }

        foreach (var target in targets)
        {
            target.Write(liveEvent);
        }
    }

    private void Remove(LiveSubscription subscription)
    {
        lock (_lock)
        {
            if (_pages.TryGetValue(subscription.UserId, out var pages) && pages.Remove(subscription) && pages.Count == 0)
            {
                _pages.Remove(subscription.UserId);
            }
        }
    }
}
