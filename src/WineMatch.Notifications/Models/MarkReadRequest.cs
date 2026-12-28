namespace WineMatch.Notifications.Models;

/// <summary>No ids: every notification of the user.</summary>
public sealed record MarkReadRequest(IReadOnlyList<Guid>? Ids);
