namespace WineMatch.Api.Models.Events;

/// <summary>Who belongs in the group chat of an event, as Events answers: the organizer apart, first to answer first.</summary>
public sealed record EventChatMembersDto(string OrganizerId, string Title, bool Open, IReadOnlyList<string> UserIds);
