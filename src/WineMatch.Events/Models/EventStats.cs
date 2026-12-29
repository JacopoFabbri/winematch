namespace WineMatch.Events.Models;

/// <summary>Counts of an event and what the viewer did with it, read in one query for a page of events.</summary>
public sealed record EventStats(
    Guid EventId,
    int Going,
    int Maybe,
    int NotGoing,
    int Invited,
    int Comments,
    EventAnswer? ViewerAnswer,
    string? ViewerInvitedBy);
