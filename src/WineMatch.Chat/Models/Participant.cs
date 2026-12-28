namespace WineMatch.Chat.Models;

/// <summary>A user in a chat, with the time up to which they read it (read receipts and unread count).</summary>
public sealed record Participant
{
    public required Guid ConversationId { get; init; }

    public required string UserId { get; init; }

    public required DateTimeOffset JoinedAt { get; init; }

    public DateTimeOffset? LastReadAt { get; init; }

    public static Participant Create(Guid conversationId, string userId, DateTimeOffset now)
    {
        return new() { ConversationId = conversationId, UserId = userId, JoinedAt = now };
    }

    public static ParticipantView ToView(Participant participant)
    {
        return new ParticipantView(participant.UserId, participant.LastReadAt);
    }
}
