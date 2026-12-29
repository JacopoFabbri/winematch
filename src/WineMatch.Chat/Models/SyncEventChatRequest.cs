namespace WineMatch.Chat.Models;

/// <summary>
/// What the chat of an event must be now. <c>UserIds</c>: who takes part, first to answer first (the organizer is always
/// in). <c>Open</c>: the option of the event. <c>Create</c>: the organizer opens the chat; otherwise only an existing
/// one is brought up to date.
/// </summary>
public sealed record SyncEventChatRequest(string? OrganizerId, string? Title, bool Open, bool Create, IReadOnlyList<string>? UserIds);
