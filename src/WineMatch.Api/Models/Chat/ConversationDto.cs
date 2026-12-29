namespace WineMatch.Api.Models.Chat;

public sealed record ConversationDto(Guid Id, string Status, string StartedBy, IReadOnlyList<ParticipantDto> Participants, DateTimeOffset CreatedAt, DateTimeOffset? ExpiresAt, DateTimeOffset? LastMessageAt, long Epoch, int Unread, Guid? EventId = null, string? Title = null);
