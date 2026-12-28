using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresMessageRepository : IMessageRepository
{
    private readonly ChatDbContext _db;

    public PostgresMessageRepository(ChatDbContext db)
    {
        _db = db;
    }

    public Task<long?> AddAsync(MlsMessage message, IReadOnlyList<WelcomeUpload> welcomes, DateTimeOffset now, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => AddInTransactionAsync(message, welcomes, now, c), ct);
    }

    /// <summary>
    /// The transaction runs inside the execution strategy: the Npgsql retry strategy refuses user transactions
    /// outside it, and retries the whole unit after a transient failure.
    /// </summary>
    private async Task<long?> AddInTransactionAsync(MlsMessage message, IReadOnlyList<WelcomeUpload> welcomes, DateTimeOffset now, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        if (message.Kind == MessageKind.Commit && !await AdvanceEpochAsync(message.ConversationId, message.Epoch, ct))
        {
            return null;
        }

        var entry = _db.Messages.Add(message);
        await _db.SaveChangesAsync(ct);
        var seq = entry.Entity.Seq;
        entry.State = EntityState.Detached;

        if (welcomes.Count > 0)
        {
            var added = new List<EntityEntry<PendingWelcome>>();
            foreach (var welcome in welcomes)
            {
                added.Add(_db.Welcomes.Add(PendingWelcome.Create(message.ConversationId, seq, message.Epoch, welcome, now)));
            }

            await _db.SaveChangesAsync(ct);
            foreach (var welcomeEntry in added)
            {
                welcomeEntry.State = EntityState.Detached;
            }
        }

        await transaction.CommitAsync(ct);
        return seq;
    }

    public Task<bool> HasApplicationMessageAsync(Guid conversationId, CancellationToken ct)
    {
        return _db.Messages.AnyAsync(m => m.ConversationId == conversationId && m.Kind == MessageKind.Application, ct);
    }

    public Task<bool> HasApplicationMessageFromAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        return _db.Messages.AnyAsync(m => m.ConversationId == conversationId && m.Kind == MessageKind.Application && m.SenderUserId == userId, ct);
    }

    public async Task<MessageList> ListAsync(Guid conversationId, long afterSeq, int limit, CancellationToken ct)
    {
        var rows = await After(conversationId, afterSeq).Take(limit + 1).ToListAsync(ct);
        var hasMore = rows.Count > limit;
        return new MessageList(rows.Take(limit).Select(MlsMessage.ToView).ToList(), hasMore);
    }

    public async Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(Guid deviceId, CancellationToken ct)
    {
        var rows = await _db.Welcomes.AsNoTracking().Where(w => w.DeviceId == deviceId).OrderBy(w => w.CommitSeq).ToListAsync(ct);
        return rows.ConvertAll(PendingWelcome.ToView);
    }

    public Task DeleteWelcomeAsync(Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        return _db.Welcomes.Where(w => w.Id == welcomeId && w.DeviceId == deviceId).ExecuteDeleteAsync(ct);
    }

    private async Task<bool> AdvanceEpochAsync(Guid conversationId, long expectedEpoch, CancellationToken ct)
    {
        return await _db.Conversations
            .Where(c => c.Id == conversationId && c.Epoch == expectedEpoch)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Epoch, c => c.Epoch + 1), ct) > 0;
    }

    internal IQueryable<MlsMessage> After(Guid conversationId, long afterSeq)
    {
        return _db.Messages.AsNoTracking().Where(m => m.ConversationId == conversationId && m.Seq > afterSeq).OrderBy(m => m.Seq);
    }
}
