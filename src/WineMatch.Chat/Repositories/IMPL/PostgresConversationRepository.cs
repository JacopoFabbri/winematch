using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;
using WineMatch.ServiceDefaults.Persistence;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresConversationRepository : IConversationRepository
{
    private readonly ChatDbContext _db;

    public PostgresConversationRepository(ChatDbContext db)
    {
        _db = db;
    }

    public Task<Conversation?> FindDirectAsync(string directKey, CancellationToken ct)
    {
        return _db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.DirectKey == directKey, ct);
    }

    public Task<bool> TryAddAsync(Conversation conversation, IReadOnlyList<Participant> participants, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => TryAddInTransactionAsync(conversation, participants, c), ct);
    }

    /// <summary>
    /// The transaction runs inside the execution strategy: the Npgsql retry strategy refuses user transactions
    /// outside it, and retries the whole unit after a transient failure.
    /// </summary>
    private async Task<bool> TryAddInTransactionAsync(Conversation conversation, IReadOnlyList<Participant> participants, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        if (!await _db.TryInsertAsync(conversation, ct))
        {
            return false;
        }

        var entries = participants.Select(_db.Participants.Add).ToList();
        await _db.SaveChangesAsync(ct);
        foreach (var entry in entries)
        {
            entry.State = EntityState.Detached;
        }

        await transaction.CommitAsync(ct);
        return true;
    }

    public Task<Conversation?> FindAsync(Guid conversationId, CancellationToken ct)
    {
        return _db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.Id == conversationId, ct);
    }

    public async Task<IReadOnlyList<Participant>> ListParticipantsAsync(Guid conversationId, CancellationToken ct)
    {
        return await _db.Participants.AsNoTracking().Where(p => p.ConversationId == conversationId).OrderBy(p => p.JoinedAt).ThenBy(p => p.UserId).ToListAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, IReadOnlyList<Participant>>> ListParticipantsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct)
    {
        var ids = conversationIds.ToArray();
        var rows = await _db.Participants.AsNoTracking().Where(p => ids.Contains(p.ConversationId)).OrderBy(p => p.JoinedAt).ThenBy(p => p.UserId).ToListAsync(ct);
        var result = new Dictionary<Guid, IReadOnlyList<Participant>>();
        foreach (var group in rows.GroupBy(ConversationIdOf))
        {
            result[group.Key] = group.ToList();
        }

        return result;
    }

    public async Task<(IReadOnlyList<Conversation> Items, int Total)> ListForUserAsync(string userId, DateTimeOffset now, PageRequest page, CancellationToken ct)
    {
        var query = VisibleTo(userId, now);
        var total = await query.CountAsync(ct);
        // Chats without messages (started by the user, nothing sent yet) go after the others.
        var items = await query
            .OrderBy(c => c.LastMessageAt == null)
            .ThenByDescending(c => c.LastMessageAt)
            .ThenByDescending(c => c.CreatedAt)
            .Skip(page.Skip)
            .Take(page.PageSize)
            .ToListAsync(ct);
        return (items, total);
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountUnreadAsync(string userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken ct)
    {
        var ids = conversationIds.ToArray();
        var rows = await (
            from m in _db.Messages
            join p in _db.Participants on m.ConversationId equals p.ConversationId
            where ids.Contains(m.ConversationId)
                && p.UserId == userId
                && m.Kind == MessageKind.Application
                && m.SenderUserId != userId
                // Who enters the chat of an event cannot read what came before.
                && m.SentAt >= p.JoinedAt
                && (p.LastReadAt == null || m.SentAt > p.LastReadAt)
            group m by m.ConversationId into g
            select new UnreadCount(g.Key, g.Count())).ToListAsync(ct);
        return rows.ToDictionary(ConversationIdOf, CountOf);
    }

    public Task SetLastMessageAsync(Guid conversationId, DateTimeOffset at, CancellationToken ct)
    {
        return _db.Conversations.Where(c => c.Id == conversationId).ExecuteUpdateAsync(s => s.SetProperty(c => c.LastMessageAt, at), ct);
    }

    public async Task<bool> MakePermanentAsync(Guid conversationId, CancellationToken ct)
    {
        return await _db.Conversations
            .Where(c => c.Id == conversationId && c.Status == ConversationStatus.Temporary)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Status, ConversationStatus.Permanent).SetProperty(c => c.ExpiresAt, (DateTimeOffset?)null), ct) > 0;
    }

    public Task MarkReadAsync(Guid conversationId, string userId, DateTimeOffset at, CancellationToken ct)
    {
        return _db.Participants
            .Where(p => p.ConversationId == conversationId && p.UserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(p => p.LastReadAt, at), ct);
    }

    public async Task<IReadOnlyList<Guid>> ListExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct)
    {
        return await _db.Conversations.AsNoTracking()
            .Where(c => c.Status == ConversationStatus.Temporary && c.ExpiresAt <= now)
            .OrderBy(c => c.ExpiresAt)
            .Select(c => c.Id)
            .Take(limit)
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<Guid>> ListIdsForUserAsync(string userId, CancellationToken ct)
    {
        return await _db.Conversations.AsNoTracking()
            .Where(c => _db.Participants.Any(p => p.ConversationId == c.Id && p.UserId == userId))
            .Where(c => c.EventId == null || c.StartedBy == userId)
            .Select(c => c.Id)
            .ToListAsync(ct);
    }

    public async Task<bool> DeleteAsync(Guid conversationId, CancellationToken ct)
    {
        return await _db.Conversations.Where(c => c.Id == conversationId).ExecuteDeleteAsync(ct) > 0;
    }

    internal IQueryable<Conversation> VisibleTo(string userId, DateTimeOffset now)
    {
        return _db.Conversations.AsNoTracking()
            .Where(c => _db.Participants.Any(p => p.ConversationId == c.Id && p.UserId == userId))
            .Where(c => c.ClosedAt == null)
            .Where(c => c.LastMessageAt != null || c.StartedBy == userId || c.EventId != null)
            .Where(c => c.Status == ConversationStatus.Permanent || c.ExpiresAt > now);
    }

    private static Guid ConversationIdOf(Participant participant)
    {
        return participant.ConversationId;
    }

    private static Guid ConversationIdOf(UnreadCount row)
    {
        return row.ConversationId;
    }

    private static int CountOf(UnreadCount row)
    {
        return row.Count;
    }
}
