namespace WineMatch.Chat.Models;

/// <summary><c>Unread</c>: application messages of the others after the viewer's last read.</summary>
public sealed record ConversationView(
    Guid Id,
    string Status,
    string StartedBy,
    IReadOnlyList<ParticipantView> Participants,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ExpiresAt,
    DateTimeOffset? LastMessageAt,
    long Epoch,
    int Unread);
