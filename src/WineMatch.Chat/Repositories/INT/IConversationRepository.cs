using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IConversationRepository
{
    Task<Conversation?> FindDirectAsync(string directKey, CancellationToken ct);

    /// <summary>Inserts the chat with its participants; false when the pair already has one (another request won).</summary>
    Task<bool> TryAddAsync(Conversation conversation, IReadOnlyList<Participant> participants, CancellationToken ct);

    Task<Conversation?> FindAsync(Guid conversationId, CancellationToken ct);

    Task<IReadOnlyList<Participant>> ListParticipantsAsync(Guid conversationId, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, IReadOnlyList<Participant>>> ListParticipantsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct);

    /// <summary>The chats of the user that have messages or were started by them, newest message first.</summary>
    Task<(IReadOnlyList<Conversation> Items, int Total)> ListForUserAsync(string userId, DateTimeOffset now, PageRequest page, CancellationToken ct);

    Task<IReadOnlyDictionary<Guid, int>> CountUnreadAsync(string userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken ct);

    Task SetLastMessageAsync(Guid conversationId, DateTimeOffset at, CancellationToken ct);

    /// <summary>Temporary → permanent; false when it was already permanent (only the first reply counts).</summary>
    Task<bool> MakePermanentAsync(Guid conversationId, CancellationToken ct);

    Task MarkReadAsync(Guid conversationId, string userId, DateTimeOffset at, CancellationToken ct);

    Task<IReadOnlyList<Guid>> ListExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct);

    Task<IReadOnlyList<Guid>> ListIdsForUserAsync(string userId, CancellationToken ct);

    /// <summary>Deletes the chat with participants, messages, welcomes and file rows.</summary>
    Task<bool> DeleteAsync(Guid conversationId, CancellationToken ct);
}
