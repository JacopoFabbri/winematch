namespace WineMatch.Events.Models;

/// <summary><see cref="PhotoIds"/> are the photos of the deleted events: the gateway deletes their files.</summary>
public sealed record UserDataDeletion(int Events, int Invitations, int Answers, int Comments, int PoolSeen, IReadOnlyList<Guid> PhotoIds);
