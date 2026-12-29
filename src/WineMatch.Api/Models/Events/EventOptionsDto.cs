namespace WineMatch.Api.Models.Events;

public sealed record EventOptionsDto(bool Answers, bool GuestListVisible, bool GuestsCanInvite, bool GroupChat);
