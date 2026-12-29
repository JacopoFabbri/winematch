namespace WineMatch.Events.Models;

/// <summary><see cref="Photos"/> are the photos of the deleted events: the gateway deletes their files.</summary>
public sealed record UserDataDeletion(int Events, int Invitations, int Answers, int Comments, int PoolSeen, IReadOnlyList<DeletedEventPhoto> Photos);
