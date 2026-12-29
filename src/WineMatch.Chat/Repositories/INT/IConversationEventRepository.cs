using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IConversationEventRepository
{
    /// <summary>False when the event is already in the chat.</summary>
    Task<bool> TryAddAsync(ConversationEvent item, CancellationToken ct);

    Task<bool> AnyAsync(Guid conversationId, CancellationToken ct);

    Task<IReadOnlyList<ConversationEvent>> ListAsync(Guid conversationId, CancellationToken ct);
}
