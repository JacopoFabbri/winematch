namespace WineMatch.Events.Models;

/// <summary>An event already shown to a user in the pool: it is not shown again.</summary>
public sealed record PoolEventSeen
{
    public required string UserId { get; init; }

    public required Guid EventId { get; init; }

    public required DateTimeOffset SeenAt { get; init; }

    public static PoolEventSeen Create(string userId, Guid eventId, DateTimeOffset now)
    {
        return new() { UserId = userId, EventId = eventId, SeenAt = now };
    }
}
