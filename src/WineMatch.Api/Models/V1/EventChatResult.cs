namespace WineMatch.Api.Models.V1;

/// <summary>
/// The group chat of an event for the viewer. <c>Status</c>: <c>Off</c> (the option is off), <c>NotOpen</c> (the
/// organizer has not opened it), <c>NotGoing</c> (only who answers "Going" enters), <c>Full</c> (no place left),
/// <c>Open</c>, the only one with <c>ChatId</c>.
/// </summary>
public sealed record EventChatResult(string Status, Guid? ChatId);
