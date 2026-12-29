using Microsoft.EntityFrameworkCore;
using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Repositories.IMPL;

public sealed class PostgresUserDataExportRepository : IUserDataExportRepository
{
    private readonly ChatDbContext _db;

    public PostgresUserDataExportRepository(ChatDbContext db)
    {
        _db = db;
    }

    public async Task<UserDataExport> ExportAsync(string userId, CancellationToken ct)
    {
        var ids = await _db.Participants.AsNoTracking().Where(p => p.UserId == userId).Select(p => p.ConversationId).ToArrayAsync(ct);
        var conversations = await _db.Conversations.AsNoTracking().Where(c => ids.Contains(c.Id)).OrderBy(c => c.CreatedAt).ToListAsync(ct);
        var participants = await _db.Participants.AsNoTracking().Where(p => ids.Contains(p.ConversationId)).OrderBy(p => p.ConversationId).ThenBy(p => p.JoinedAt)
            // When the others read is their data, and their read receipts may be off.
            .Select(p => new Participant { ConversationId = p.ConversationId, UserId = p.UserId, JoinedAt = p.JoinedAt, LastReadAt = p.UserId == userId ? p.LastReadAt : null })
            .ToListAsync(ct);
        // EF projection: the encrypted bytes stay out.
        var messages = await _db.Messages.AsNoTracking()
            .Where(m => m.SenderUserId == userId)
            .OrderBy(m => m.Seq)
            .Select(m => new ExportedMessage(m.Seq, m.ConversationId, m.Kind, m.SentAt))
            .ToListAsync(ct);
        var events = await _db.ConversationEvents.AsNoTracking().Where(e => e.SenderUserId == userId).OrderBy(e => e.SentAt).ToListAsync(ct);
        var files = await _db.Files.AsNoTracking().Where(f => f.UploaderId == userId).OrderBy(f => f.CreatedAt).ToListAsync(ct);
        var devices = await _db.Devices.AsNoTracking().Where(d => d.UserId == userId).OrderBy(d => d.CreatedAt).ToListAsync(ct);
        var preferences = await _db.Preferences.AsNoTracking().FirstOrDefaultAsync(p => p.UserId == userId, ct);
        return new UserDataExport(conversations, participants, messages, events, files, devices, preferences);
    }
}
