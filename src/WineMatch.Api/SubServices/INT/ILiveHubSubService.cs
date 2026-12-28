using WineMatch.Api.Models.Live;

namespace WineMatch.Api.SubServices.INT;

/// <summary>The open pages of this gateway instance, in memory.</summary>
public interface ILiveHubSubService
{
    /// <summary>Null when the user already has the most pages open.</summary>
    LiveSubscription? TrySubscribe(string userId);

    void Publish(IEnumerable<string> userIds, LiveEvent liveEvent);
}
