namespace WineMatch.ServiceDefaults.Contracts;

// Profiles ──ProfileChanged──▶ Discovery (discovery.profile-changed): Discovery reads the profile and the taste card
// again from Profiles and rebuilds the taste vector of the pool. The event carries only the id, so the order of
// arrival does not matter and a redelivery rebuilds the same vector.

/// <summary>The profile or the taste card of <paramref name="UserId"/> changed, or the profile was deleted.</summary>
public sealed record ProfileChanged(string UserId, DateTimeOffset At);
