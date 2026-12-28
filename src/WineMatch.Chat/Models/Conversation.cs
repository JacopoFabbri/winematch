namespace WineMatch.Chat.Models;

/// <summary>
/// A chat. The server sees who talks with whom and when, never the content: messages are MLS ciphertexts. The
/// epoch mirrors the MLS group epoch, so commits are applied in one order by every device.
/// </summary>
public sealed record Conversation
{
    public required Guid Id { get; init; }

    /// <summary>"<c>userA|userB</c>" in ordinal order: one direct chat per pair of users.</summary>
    public required string DirectKey { get; init; }

    public required ConversationStatus Status { get; init; }

    public required string StartedBy { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    /// <summary>Null once the chat is permanent.</summary>
    public DateTimeOffset? ExpiresAt { get; init; }

    /// <summary>Time of the last application message; null while the chat has none.</summary>
    public DateTimeOffset? LastMessageAt { get; init; }

    public required long Epoch { get; init; }

    public static Conversation CreateDirect(string startedBy, string otherUserId, DateTimeOffset now, TimeSpan lifetime)
    {
        return new()
        {
            Id = Guid.CreateVersion7(now),
            DirectKey = DirectKeyOf(startedBy, otherUserId),
            Status = ConversationStatus.Temporary,
            StartedBy = startedBy,
            CreatedAt = now,
            ExpiresAt = now + lifetime,
            Epoch = 0,
        };
    }

    public static string DirectKeyOf(string a, string b)
    {
        return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a;
    }

    public bool IsExpiredAt(DateTimeOffset now)
    {
        return Status == ConversationStatus.Temporary && ExpiresAt <= now;
    }

    public ConversationView ToView(IReadOnlyList<Participant> participants, int unread)
    {
        return new ConversationView(
            Id,
            Status.ToString(),
            StartedBy,
            participants.Select(Participant.ToView).ToList(),
            CreatedAt,
            ExpiresAt,
            LastMessageAt,
            Epoch,
            unread);
    }
}
