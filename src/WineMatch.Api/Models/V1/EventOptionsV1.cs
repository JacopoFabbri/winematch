namespace WineMatch.Api.Models.V1;

/// <summary>
/// What the organizer turns on, all off by default: answers (Going/Maybe/Not going), the guest list for the guests,
/// guests inviting others, the group chat of the event (stored; the chat itself is not there yet).
/// </summary>
public sealed record EventOptionsV1(bool Answers, bool GuestListVisible, bool GuestsCanInvite, bool GroupChat);
