namespace WineMatch.Api.Models.V1;

/// <summary>A chat: <c>Temporary</c> until the other person replies (it expires at <c>ExpiresAt</c>), then <c>Permanent</c>. <c>Epoch</c> is the MLS epoch the next message must use.</summary>
public sealed record ChatResult(Guid Id, string Status, string StartedBy, IReadOnlyList<ChatParticipantResult> Participants, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? LastMessageAt, long Epoch, int Unread);
