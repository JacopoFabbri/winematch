namespace WineMatch.Events.Models;

public sealed record EventResponse
{
    public required Guid EventId { get; init; }

    public required string UserId { get; init; }

    public required EventAnswer Answer { get; init; }

    public required DateTimeOffset AnsweredAt { get; init; }

    public static EventResponse Create(Guid eventId, string userId, EventAnswer answer, DateTimeOffset now)
    {
        return new() { EventId = eventId, UserId = userId, Answer = answer, AnsweredAt = now };
    }
}
