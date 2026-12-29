namespace WineMatch.Events.Models;

/// <summary><see cref="Created"/> is false when the user was already invited (or is the organizer).</summary>
public sealed record InviteResult(bool Created);
