namespace WineMatch.Chat.Models;

/// <summary>
/// A chat: of two people, or of an event (its organizer and who answered "Going"). The server sees who talks with whom and when, never the content: messages are MLS ciphertexts. The
/// epoch mirrors the MLS group epoch, so commits are applied in one order by every device.
/// </summary>
public sealed record Conversation
{
    public required Guid Id { get; init; }

    /// <summary>"<c>userA|userB</c>" in ordinal order: one direct chat per pair of users; null for the chat of an event.</summary>
    public string? DirectKey { get; init; }

    /// <summary>Set only for the chat of an event: one per event.</summary>
    public Guid? EventId { get; init; }

    /// <summary>The title of the event, copied here at every sync; null in a direct chat.</summary>
    public string? Title { get; init; }

    /// <summary>The organizer turned the group chat off: hidden from everybody, kept for when it is turned on again.</summary>
    public DateTimeOffset? ClosedAt { get; init; }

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

    /// <summary>Never expires: it lives as long as its event.</summary>
    public static Conversation CreateForEvent(Guid eventId, string organizerId, string? title, DateTimeOffset now)
    {
        return new()
        {
            Id = Guid.CreateVersion7(now),
            EventId = eventId,
            Title = title,
            Status = ConversationStatus.Permanent,
            StartedBy = organizerId,
            CreatedAt = now,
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
            unread,
            EventId,
            Title);
    }
}
