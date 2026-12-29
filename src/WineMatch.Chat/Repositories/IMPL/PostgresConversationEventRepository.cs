using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresConversationEventRepository : IConversationEventRepository
{
    private readonly ChatDbContext _db;

    public PostgresConversationEventRepository(ChatDbContext db)
    {
        _db = db;
    }

    public Task<bool> TryAddAsync(ConversationEvent item, CancellationToken ct)
    {
        return _db.TryInsertAsync(item, ct);
    }

    public Task<bool> AnyAsync(Guid conversationId, CancellationToken ct)
    {
        return _db.ConversationEvents.AnyAsync(e => e.ConversationId == conversationId, ct);
    }

    public async Task<IReadOnlyList<ConversationEvent>> ListAsync(Guid conversationId, CancellationToken ct)
    {
        return await _db.ConversationEvents.AsNoTracking().Where(e => e.ConversationId == conversationId).OrderBy(e => e.SentAt).ThenBy(e => e.EventId).ToListAsync(ct);
    }
}
