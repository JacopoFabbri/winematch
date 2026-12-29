using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Tests.Fakes;

public sealed class InMemoryConversationEventStore : IConversationEventRepository
{
    private readonly Lock _gate = new();
    private readonly List<ConversationEvent> _items = [];

    public Task<bool> TryAddAsync(ConversationEvent item, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_items.Exists(e => e.ConversationId == item.ConversationId && e.EventId == item.EventId))
            {
                return Task.FromResult(false);
            }

            _items.Add(item);
            return Task.FromResult(true);
        }
    }

    public Task<bool> AnyAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_items.Exists(e => e.ConversationId == conversationId));
        }
    }

    public Task<IReadOnlyList<ConversationEvent>> ListAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<ConversationEvent>>(_items.Where(e => e.ConversationId == conversationId).OrderBy(e => e.SentAt).ToList());
        }
    }
}
