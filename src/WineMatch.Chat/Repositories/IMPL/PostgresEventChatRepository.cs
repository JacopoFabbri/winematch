using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresEventChatRepository : IEventChatRepository
{
    private readonly ChatDbContext _db;

    public PostgresEventChatRepository(ChatDbContext db)
    {
        _db = db;
    }

    public Task<Conversation?> FindAsync(Guid eventId, CancellationToken ct)
    {
        return _db.Conversations.AsNoTracking().FirstOrDefaultAsync(c => c.EventId == eventId, ct);
    }

    public Task UpdateAsync(Guid conversationId, string? title, DateTimeOffset? closedAt, CancellationToken ct)
    {
        return _db.Conversations
            .Where(c => c.Id == conversationId)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Title, title).SetProperty(c => c.ClosedAt, closedAt), ct);
    }

    public Task ChangeParticipantsAsync(Guid conversationId, IReadOnlyList<Participant> entered, IReadOnlyList<string> left, CancellationToken ct)
    {
        // The Npgsql retry strategy wants the transaction inside it.
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => ChangeInTransactionAsync(conversationId, entered, left, c), ct);
    }

    public async Task<IReadOnlyList<Guid>> ListTouchedByAsync(string userId, CancellationToken ct)
    {
        return await _db.Conversations.AsNoTracking()
            .Where(c => c.EventId != null && c.StartedBy != userId)
            .Where(c => _db.Participants.Any(p => p.ConversationId == c.Id && p.UserId == userId)
                || _db.Messages.Any(m => m.ConversationId == c.Id && m.SenderUserId == userId)
                || _db.Files.Any(f => f.ConversationId == c.Id && f.UploaderId == userId))
            .Select(c => c.Id)
            .ToListAsync(ct);
    }

    public Task<IReadOnlyList<string>> EraseUserAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        var strategy = _db.Database.CreateExecutionStrategy();
        return strategy.ExecuteAsync(c => EraseInTransactionAsync(conversationId, userId, c), ct);
    }

    private async Task ChangeInTransactionAsync(Guid conversationId, IReadOnlyList<Participant> entered, IReadOnlyList<string> left, CancellationToken ct)
    {
        _db.ChangeTracker.Clear();
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        // Two answers at once bring the same people: the second change waits here and finds them already in.
        await _db.Conversations.Where(c => c.Id == conversationId).ExecuteUpdateAsync(s => s.SetProperty(c => c.Title, c => c.Title), ct);
        if (left.Count > 0)
        {
            var gone = left.ToArray();
            await _db.Participants.Where(p => p.ConversationId == conversationId && gone.Contains(p.UserId)).ExecuteDeleteAsync(ct);
            await _db.Welcomes
                .Where(w => w.ConversationId == conversationId && _db.Devices.Any(d => d.DeviceId == w.DeviceId && gone.Contains(d.UserId)))
                .ExecuteDeleteAsync(ct);
        }

        var present = await _db.Participants.Where(p => p.ConversationId == conversationId).Select(p => p.UserId).ToListAsync(ct);
        foreach (var participant in entered)
        {
            if (!present.Contains(participant.UserId, StringComparer.Ordinal))
            {
                _db.Participants.Add(participant);
            }
        }

        await _db.SaveChangesAsync(ct);
        await transaction.CommitAsync(ct);
        _db.ChangeTracker.Clear();
    }

    private async Task<IReadOnlyList<string>> EraseInTransactionAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync(ct);
        await _db.Participants.Where(p => p.ConversationId == conversationId && p.UserId == userId).ExecuteDeleteAsync(ct);
        await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderUserId == userId && m.Kind == MessageKind.Application)
            .ExecuteDeleteAsync(ct);
        await _db.Messages
            .Where(m => m.ConversationId == conversationId && m.SenderUserId == userId)
            .ExecuteUpdateAsync(s => s.SetProperty(m => m.SenderUserId, string.Empty), ct);
        var files = _db.Files.Where(f => f.ConversationId == conversationId && f.UploaderId == userId);
        var keys = await files.Select(f => f.StorageKey).ToListAsync(ct);
        await files.ExecuteDeleteAsync(ct);
        await transaction.CommitAsync(ct);
        return keys;
    }
}
