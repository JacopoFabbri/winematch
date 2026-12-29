namespace WineMatch.Events.Models;

/// <summary>
/// What the organizer turns on for one event; all off by default (an event without answers is only informative).
/// <see cref="GroupChat"/> is stored but no group chat is created yet (open point in PIANO.md).
/// </summary>
public sealed record EventOptions(bool Answers, bool GuestListVisible, bool GuestsCanInvite, bool GroupChat)
{
    public static EventOptions None { get; } = new(false, false, false, false);
}
