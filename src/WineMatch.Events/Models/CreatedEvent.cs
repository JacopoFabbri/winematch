namespace WineMatch.Events.Models;

public sealed record CreatedEvent(SocialEvent Event, bool IsNew);
