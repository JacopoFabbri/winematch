using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

/// <summary>What only the chats of events need; reading, listing and deleting are in <see cref="IConversationRepository"/>.</summary>
public interface IEventChatRepository
{
    Task<Conversation?> FindAsync(Guid eventId, CancellationToken ct);

    Task UpdateAsync(Guid conversationId, string? title, DateTimeOffset? closedAt, CancellationToken ct);

    /// <summary>In one transaction. Someone already in is left as they are; who leaves also loses the welcomes not read yet.</summary>
    Task ChangeParticipantsAsync(Guid conversationId, IReadOnlyList<Participant> entered, IReadOnlyList<string> left, CancellationToken ct);

    /// <summary>The chats of events of others where the user is, wrote or sent a file.</summary>
    Task<IReadOnlyList<Guid>> ListTouchedByAsync(string userId, CancellationToken ct);

    /// <summary>
    /// Deletes participant, application messages and files of the user and takes their id off the commits. Returns the
    /// storage keys of the files.
    /// </summary>
    Task<IReadOnlyList<string>> EraseUserAsync(Guid conversationId, string userId, CancellationToken ct);
}
