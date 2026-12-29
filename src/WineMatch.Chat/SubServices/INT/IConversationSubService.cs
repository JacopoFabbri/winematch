using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

public interface IConversationSubService
{
    /// <summary>
    /// The direct chat of the two users, created (temporary, started by <paramref name="userId"/>) when there is
    /// none; an expired one is deleted first. Throws <c>CHAT_SELF</c> and <c>VALIDATION_FAILED</c>.
    /// </summary>
    Task<(RequiredConversation Chat, RemovedConversation? Expired)> StartDirectAsync(string userId, string? otherUserId, DateTimeOffset now, CancellationToken ct);

    /// <summary>A chat of the user. Throws <c>CONVERSATION_NOT_FOUND</c> (404) also when the user is not in it, it expired or it is closed.</summary>
    Task<RequiredConversation> RequireAsync(string userId, Guid conversationId, DateTimeOffset now, CancellationToken ct);

    Task<ConversationView> ViewAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<ConversationPage> ListAsync(string userId, PageRequest page, DateTimeOffset now, CancellationToken ct);

    /// <summary>Records a chat message: last message time, and the move to permanent at the first reply.</summary>
    Task<ApplicationTransition> RecordApplicationAsync(Conversation conversation, string senderId, bool hadApplicationMessage, DateTimeOffset now, CancellationToken ct);

    Task MarkReadAsync(Guid conversationId, string userId, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<Guid>> ListExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct);

    /// <summary>The chats that go with the account of the user: the direct ones and those of their own events.</summary>
    Task<IReadOnlyList<Guid>> ListIdsForUserAsync(string userId, CancellationToken ct);

    /// <summary>Deletes the chat with everything in it; null when it was already gone.</summary>
    Task<RemovedConversation?> DeleteAsync(Guid conversationId, CancellationToken ct);
}
