namespace WineMatch.Events.Models;

public sealed record DeletedUserEvents(int Events, int Invitations, int Answers, int PoolSeen, IReadOnlyList<DeletedEventPhoto> Photos);
