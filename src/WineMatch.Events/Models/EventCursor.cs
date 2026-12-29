namespace WineMatch.Events.Models;

/// <summary>Where the next page of upcoming events starts: the events after this one (soonest first, ties by id).</summary>
public sealed record EventCursor(DateTimeOffset At, Guid Id)
{
    public static EventCursor? Create(DateTimeOffset? at, Guid? id)
    {
        if (at is null || id is null)
        {
            return null;
        }

        return new EventCursor(at.Value.ToUniversalTime(), id.Value);
    }

    public static EventCursor From(SocialEvent item)
    {
        return new EventCursor(item.StartsAt, item.Id);
    }
}
