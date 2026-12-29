using WineMatch.Chat.Models;
using WineMatch.Chat.Repositories.INT;

namespace WineMatch.Chat.Tests.Fakes;

/// <summary>Every chat repository in memory, behind one lock: same contracts as the Postgres ones.</summary>
public sealed class InMemoryChatStore : IDeviceRepository, IKeyPackageRepository, IConversationRepository, IEventChatRepository, IMessageRepository, IChatFileRepository
{
    private readonly Lock _gate = new();
    private readonly List<Device> _devices = [];
    private readonly List<StoredKeyPackage> _packages = [];
    private readonly List<Conversation> _conversations = [];
    private readonly List<Participant> _participants = [];
    private readonly List<MlsMessage> _messages = [];
    private readonly List<PendingWelcome> _welcomes = [];
    private readonly List<ChatFile> _files = [];
    private long _seq;

    // Test helpers.
    public void Expire(Guid conversationId, DateTimeOffset at)
    {
        lock (_gate)
        {
            var index = _conversations.FindIndex(c => c.Id == conversationId);
            _conversations[index] = _conversations[index] with { ExpiresAt = at };
        }
    }

    public bool Exists(Guid conversationId)
    {
        lock (_gate)
        {
            return _conversations.Any(c => c.Id == conversationId);
        }
    }

    // Devices.
    public Task AddAsync(Device device, CancellationToken ct)
    {
        lock (_gate)
        {
            _devices.Add(device);
        }

        return Task.CompletedTask;
    }

    Task<Device?> IDeviceRepository.FindAsync(Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_devices.FirstOrDefault(d => d.DeviceId == deviceId));
        }
    }

    public Task<IReadOnlyList<Device>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Device>>(_devices.Where(d => userIds.Contains(d.UserId)).OrderBy(d => d.UserId, StringComparer.Ordinal).ThenBy(d => d.CreatedAt).ToList());
        }
    }

    public Task<int> CountAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_devices.Count(d => d.UserId == userId));
        }
    }

    public Task TouchAsync(Guid deviceId, DateTimeOffset now, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task<bool> DeleteAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            var removed = _devices.RemoveAll(d => d.DeviceId == deviceId && d.UserId == userId) > 0;
            if (removed)
            {
                _packages.RemoveAll(k => k.DeviceId == deviceId);
                _welcomes.RemoveAll(w => w.DeviceId == deviceId);
            }

            return Task.FromResult(removed);
        }
    }

    Task<int> IDeviceRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            var ids = _devices.Where(d => d.UserId == userId).Select(d => d.DeviceId).ToHashSet();
            _welcomes.RemoveAll(w => ids.Contains(w.DeviceId));
            return Task.FromResult(_devices.RemoveAll(d => d.UserId == userId));
        }
    }

    // Key packages.
    public Task AddAsync(IReadOnlyList<StoredKeyPackage> packages, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var package in packages)
            {
                if (package.IsLastResort)
                {
                    _packages.RemoveAll(k => k.DeviceId == package.DeviceId && k.IsLastResort && k.Id != package.Id);
                }

                if (!_packages.Any(k => k.Id == package.Id))
                {
                    _packages.Add(package);
                }
            }
        }

        return Task.CompletedTask;
    }

    Task<KeyPackageCount> IKeyPackageRepository.CountAsync(Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(new KeyPackageCount(_packages.Count(k => k.DeviceId == deviceId && !k.IsLastResort), _packages.Any(k => k.DeviceId == deviceId && k.IsLastResort)));
        }
    }

    public Task<StoredKeyPackage?> ClaimAsync(Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            var single = _packages.Where(k => k.DeviceId == deviceId && !k.IsLastResort).OrderBy(k => k.CreatedAt).ThenBy(k => k.Id).FirstOrDefault();
            if (single is not null)
            {
                _packages.Remove(single);
                return Task.FromResult<StoredKeyPackage?>(single);
            }

            return Task.FromResult(_packages.FirstOrDefault(k => k.DeviceId == deviceId && k.IsLastResort));
        }
    }

    Task<int> IKeyPackageRepository.DeleteUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_packages.RemoveAll(k => k.UserId == userId));
        }
    }

    // Conversations.
    public Task<Conversation?> FindDirectAsync(string directKey, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_conversations.FirstOrDefault(c => c.DirectKey == directKey));
        }
    }

    public Task<bool> TryAddAsync(Conversation conversation, IReadOnlyList<Participant> participants, CancellationToken ct)
    {
        lock (_gate)
        {
            if (_conversations.Any(c => conversation.EventId is null ? c.DirectKey == conversation.DirectKey : c.EventId == conversation.EventId))
            {
                return Task.FromResult(false);
            }

            _conversations.Add(conversation);
            _participants.AddRange(participants);
            return Task.FromResult(true);
        }
    }

    Task<Conversation?> IConversationRepository.FindAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_conversations.FirstOrDefault(c => c.Id == conversationId));
        }
    }

    public Task<IReadOnlyList<Participant>> ListParticipantsAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Participant>>(_participants.Where(p => p.ConversationId == conversationId).ToList());
        }
    }

    public Task<IReadOnlyDictionary<Guid, IReadOnlyList<Participant>>> ListParticipantsAsync(IReadOnlyCollection<Guid> conversationIds, CancellationToken ct)
    {
        lock (_gate)
        {
            IReadOnlyDictionary<Guid, IReadOnlyList<Participant>> result = _participants
                .Where(p => conversationIds.Contains(p.ConversationId))
                .GroupBy(p => p.ConversationId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<Participant>)g.ToList());
            return Task.FromResult(result);
        }
    }

    public Task<(IReadOnlyList<Conversation> Items, int Total)> ListForUserAsync(string userId, DateTimeOffset now, PageRequest page, CancellationToken ct)
    {
        lock (_gate)
        {
            var visible = _conversations
                .Where(c => _participants.Any(p => p.ConversationId == c.Id && p.UserId == userId))
                .Where(c => c.ClosedAt == null)
                .Where(c => c.LastMessageAt != null || c.StartedBy == userId || c.EventId != null)
                .Where(c => c.Status == ConversationStatus.Permanent || c.ExpiresAt > now)
                .OrderBy(c => c.LastMessageAt == null)
                .ThenByDescending(c => c.LastMessageAt)
                .ThenByDescending(c => c.CreatedAt)
                .ToList();
            return Task.FromResult<(IReadOnlyList<Conversation>, int)>((visible.Skip(page.Skip).Take(page.PageSize).ToList(), visible.Count));
        }
    }

    public Task<IReadOnlyDictionary<Guid, int>> CountUnreadAsync(string userId, IReadOnlyCollection<Guid> conversationIds, CancellationToken ct)
    {
        lock (_gate)
        {
            var result = new Dictionary<Guid, int>();
            foreach (var id in conversationIds)
            {
                var me = _participants.First(p => p.ConversationId == id && p.UserId == userId);
                var count = _messages.Count(m => m.ConversationId == id && m.Kind == MessageKind.Application && m.SenderUserId != userId && m.SentAt >= me.JoinedAt && (me.LastReadAt == null || m.SentAt > me.LastReadAt));
                if (count > 0)
                {
                    result[id] = count;
                }
            }

            return Task.FromResult<IReadOnlyDictionary<Guid, int>>(result);
        }
    }

    public Task SetLastMessageAsync(Guid conversationId, DateTimeOffset at, CancellationToken ct)
    {
        Update(conversationId, c => c with { LastMessageAt = at });
        return Task.CompletedTask;
    }

    public Task<bool> MakePermanentAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            var index = _conversations.FindIndex(c => c.Id == conversationId && c.Status == ConversationStatus.Temporary);
            if (index < 0)
            {
                return Task.FromResult(false);
            }

            _conversations[index] = _conversations[index] with { Status = ConversationStatus.Permanent, ExpiresAt = null };
            return Task.FromResult(true);
        }
    }

    public Task MarkReadAsync(Guid conversationId, string userId, DateTimeOffset at, CancellationToken ct)
    {
        lock (_gate)
        {
            var index = _participants.FindIndex(p => p.ConversationId == conversationId && p.UserId == userId);
            _participants[index] = _participants[index] with { LastReadAt = at };
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> ListExpiredAsync(DateTimeOffset now, int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Guid>>(_conversations.Where(c => c.Status == ConversationStatus.Temporary && c.ExpiresAt <= now).Take(limit).Select(c => c.Id).ToList());
        }
    }

    public Task<IReadOnlyList<Guid>> ListIdsForUserAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Guid>>(_conversations
                .Where(c => _participants.Any(p => p.ConversationId == c.Id && p.UserId == userId) && (c.EventId is null || c.StartedBy == userId))
                .Select(c => c.Id)
                .ToList());
        }
    }

    Task<bool> IConversationRepository.DeleteAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            var removed = _conversations.RemoveAll(c => c.Id == conversationId) > 0;
            _participants.RemoveAll(p => p.ConversationId == conversationId);
            _messages.RemoveAll(m => m.ConversationId == conversationId);
            _welcomes.RemoveAll(w => w.ConversationId == conversationId);
            _files.RemoveAll(f => f.ConversationId == conversationId);
            return Task.FromResult(removed);
        }
    }

    // Chats of events.
    Task<Conversation?> IEventChatRepository.FindAsync(Guid eventId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_conversations.FirstOrDefault(c => c.EventId == eventId));
        }
    }

    public Task UpdateAsync(Guid conversationId, string? title, DateTimeOffset? closedAt, CancellationToken ct)
    {
        Update(conversationId, c => c with { Title = title, ClosedAt = closedAt });
        return Task.CompletedTask;
    }

    public Task ChangeParticipantsAsync(Guid conversationId, IReadOnlyList<Participant> entered, IReadOnlyList<string> left, CancellationToken ct)
    {
        lock (_gate)
        {
            _participants.RemoveAll(p => p.ConversationId == conversationId && left.Contains(p.UserId));
            _participants.AddRange(entered);
        }

        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<Guid>> ListTouchedByAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<Guid>>(_conversations
                .Where(c => c.EventId is not null && c.StartedBy != userId)
                .Where(c => _participants.Any(p => p.ConversationId == c.Id && p.UserId == userId) || _messages.Any(m => m.ConversationId == c.Id && m.SenderUserId == userId))
                .Select(c => c.Id)
                .ToList());
        }
    }

    public Task<IReadOnlyList<string>> EraseUserAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            _participants.RemoveAll(p => p.ConversationId == conversationId && p.UserId == userId);
            _messages.RemoveAll(m => m.ConversationId == conversationId && m.SenderUserId == userId && m.Kind == MessageKind.Application);
            var keys = _files.Where(f => f.ConversationId == conversationId && f.UploaderId == userId).Select(f => f.StorageKey).ToList();
            _files.RemoveAll(f => f.ConversationId == conversationId && f.UploaderId == userId);
            return Task.FromResult<IReadOnlyList<string>>(keys);
        }
    }

    // Messages.
    public Task<long?> AddAsync(MlsMessage message, IReadOnlyList<WelcomeUpload> welcomes, DateTimeOffset now, CancellationToken ct)
    {
        lock (_gate)
        {
            if (message.Kind == MessageKind.Commit)
            {
                var index = _conversations.FindIndex(c => c.Id == message.ConversationId && c.Epoch == message.Epoch);
                if (index < 0)
                {
                    return Task.FromResult<long?>(null);
                }

                _conversations[index] = _conversations[index] with { Epoch = message.Epoch + 1 };
            }

            var seq = ++_seq;
            _messages.Add(message with { Seq = seq });
            foreach (var welcome in welcomes)
            {
                _welcomes.Add(PendingWelcome.Create(message.ConversationId, seq, message.Epoch, welcome, now));
            }

            return Task.FromResult<long?>(seq);
        }
    }

    public Task<bool> HasApplicationMessageAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_messages.Any(m => m.ConversationId == conversationId && m.Kind == MessageKind.Application));
        }
    }

    public Task<bool> HasApplicationMessageFromAsync(Guid conversationId, string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_messages.Any(m => m.ConversationId == conversationId && m.Kind == MessageKind.Application && m.SenderUserId == userId));
        }
    }

    Task<MessageList> IMessageRepository.ListAsync(Guid conversationId, long afterSeq, int limit, CancellationToken ct)
    {
        lock (_gate)
        {
            var rows = _messages.Where(m => m.ConversationId == conversationId && m.Seq > afterSeq).OrderBy(m => m.Seq).ToList();
            return Task.FromResult(new MessageList(rows.Take(limit).Select(MlsMessage.ToView).ToList(), rows.Count > limit));
        }
    }

    public Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<WelcomeView>>(_welcomes.Where(w => w.DeviceId == deviceId).OrderBy(w => w.CommitSeq).Select(PendingWelcome.ToView).ToList());
        }
    }

    public Task DeleteWelcomeAsync(Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        lock (_gate)
        {
            _welcomes.RemoveAll(w => w.Id == welcomeId && w.DeviceId == deviceId);
        }

        return Task.CompletedTask;
    }

    // Files.
    public Task AddAsync(ChatFile file, CancellationToken ct)
    {
        lock (_gate)
        {
            if (!_files.Any(f => f.Id == file.Id))
            {
                _files.Add(file);
            }
        }

        return Task.CompletedTask;
    }

    Task<ChatFile?> IChatFileRepository.FindAsync(Guid conversationId, Guid fileId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_files.FirstOrDefault(f => f.Id == fileId && f.ConversationId == conversationId));
        }
    }

    public Task<IReadOnlyList<string>> ListKeysAsync(Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<string>>(_files.Where(f => f.ConversationId == conversationId).Select(f => f.StorageKey).ToList());
        }
    }

    private void Update(Guid conversationId, Func<Conversation, Conversation> change)
    {
        lock (_gate)
        {
            var index = _conversations.FindIndex(c => c.Id == conversationId);
            _conversations[index] = change(_conversations[index]);
        }
    }
}
