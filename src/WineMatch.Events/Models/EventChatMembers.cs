namespace WineMatch.Events.Models;

/// <summary>
/// Who belongs in the group chat of an event. <c>Open</c>: the organizer wants it (and the answers, which decide who is
/// in, are on). <c>UserIds</c>: who answered "Going" and still sees the event, first to answer first; without the organizer.
/// </summary>
public sealed record EventChatMembers(string OrganizerId, string Title, bool Open, IReadOnlyList<string> UserIds);
