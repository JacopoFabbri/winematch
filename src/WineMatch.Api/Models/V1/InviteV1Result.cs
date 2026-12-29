namespace WineMatch.Api.Models.V1;

/// <summary><see cref="ChatId"/>: the chat the event was sent in (invitations from the pool).</summary>
public sealed record InviteV1Result(bool Created, Guid? ChatId);
