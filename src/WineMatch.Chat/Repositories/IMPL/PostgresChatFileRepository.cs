using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresChatFileRepository : IChatFileRepository
{
    private readonly ChatDbContext _db;

    public PostgresChatFileRepository(ChatDbContext db)
    {
        _db = db;
    }

    public Task AddAsync(ChatFile file, CancellationToken ct)
    {
        return _db.TryInsertAsync(file, ct);
    }

    public Task<ChatFile?> FindAsync(Guid conversationId, Guid fileId, CancellationToken ct)
    {
        return _db.Files.AsNoTracking().FirstOrDefaultAsync(f => f.Id == fileId && f.ConversationId == conversationId, ct);
    }

    public async Task<IReadOnlyList<string>> ListKeysAsync(Guid conversationId, CancellationToken ct)
    {
        return await _db.Files.AsNoTracking().Where(f => f.ConversationId == conversationId).Select(f => f.StorageKey).ToListAsync(ct);
    }
}
