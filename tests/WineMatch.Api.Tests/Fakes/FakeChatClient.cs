using System.Text.Json;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Api.Tests.Fakes;

/// <summary>
/// Chat in memory: direct chats between two users, messages stored as sent, files by id. Errors are the codes and
/// statuses the Chat service answers, as DownstreamClient would throw them.
/// </summary>
public sealed class FakeChatClient : IChatClient
{
    private static readonly DateTimeOffset Now = new(2026, 12, 1, 10, 0, 0, TimeSpan.Zero);

    private readonly Lock _gate = new();
    private readonly Dictionary<Guid, ConversationDto> _chats = [];
    private readonly Dictionary<Guid, List<ChatMessageDto>> _messages = [];
    private readonly Dictionary<Guid, ChatFileDto> _files = [];
    private readonly List<ChatDeviceDto> _devices = [];
    private readonly Dictionary<Guid, List<ConversationEventDto>> _events = [];

    /// <summary>People of the chat of an event; more find it full.</summary>
    public int MaxEventParticipants { get; set; } = 50;

    /// <summary>The syncs of the chats of events fail, as if the Chat service were down.</summary>
    public bool FailEventSync { get; set; }

    public Task<EventChatDto> SyncEventChatAsync(Guid eventId, SyncEventChatDto request, CancellationToken ct)
    {
        if (FailEventSync)
        {
            throw new WineMatchException(ErrorCodes.ServiceUnavailable, "Chat down.", StatusCodes.Status503ServiceUnavailable);
        }

        lock (_gate)
        {
            var chat = _chats.Values.FirstOrDefault(c => c.EventId == eventId);
            if (!request.Open || (chat is null && !request.Create))
            {
                return Task.FromResult(EventChatDto.None);
            }

            var people = new[] { request.OrganizerId }.Concat(request.UserIds).Distinct().Take(MaxEventParticipants).ToList();
            var participants = people.Select(id => new ParticipantDto(id, null)).ToList();
            chat = (chat ?? new ConversationDto(Guid.NewGuid(), "Permanent", request.OrganizerId, participants, Now, null, null, 0, 0, eventId)) with { Participants = participants, Title = request.Title };
            _chats[chat.Id] = chat;
            return Task.FromResult(new EventChatDto(chat.Id, people));
        }
    }

    public Task DeleteEventChatAsync(Guid eventId, CancellationToken ct)
    {
        lock (_gate)
        {
            foreach (var chat in _chats.Values.Where(c => c.EventId == eventId).ToList())
            {
                _chats.Remove(chat.Id);
            }
        }

        return Task.CompletedTask;
    }

    /// <summary>The next register of a file fails, as if the Chat service were down.</summary>
    public bool FailFileRegistration { get; set; }

    public Task<ChatDeviceDto> RegisterDeviceAsync(string userId, RegisterChatDeviceDto request, CancellationToken ct)
    {
        var device = new ChatDeviceDto(Guid.NewGuid(), userId, request.SignaturePublicKey ?? [], Now, Now);
        lock (_gate)
        {
            _devices.Add(device);
        }

        return Task.FromResult(device);
    }

    public Task<IReadOnlyList<ChatDeviceDto>> ListDevicesAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult<IReadOnlyList<ChatDeviceDto>>(_devices.Where(d => d.UserId == userId).ToList());
        }
    }

    public Task RemoveDeviceAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        lock (_gate)
        {
            _devices.RemoveAll(d => d.UserId == userId && d.DeviceId == deviceId);
        }

        return Task.CompletedTask;
    }

    public Task<KeyPackageCountDto> UploadKeyPackagesAsync(string userId, Guid deviceId, UploadKeyPackagesDto request, CancellationToken ct)
    {
        return Task.FromResult(new KeyPackageCountDto(request.KeyPackages?.Count ?? 0, request.KeyPackages?.Any(k => k.IsLastResort) ?? false));
    }

    public Task<KeyPackageCountDto> CountKeyPackagesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return Task.FromResult(new KeyPackageCountDto(0, false));
    }

    public Task<IReadOnlyList<ChatWelcomeDto>> ListWelcomesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return Task.FromResult<IReadOnlyList<ChatWelcomeDto>>([]);
    }

    public Task AcknowledgeWelcomeAsync(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        return Task.CompletedTask;
    }

    public Task<ConversationDetailDto> StartAsync(string userId, StartConversationDto request, CancellationToken ct)
    {
        if (request.UserId == userId)
        {
            throw new WineMatchException(ErrorCodes.ChatSelf, "Chat with yourself.");
        }

        lock (_gate)
        {
            var existing = _chats.Values.FirstOrDefault(c => c.EventId is null && c.Participants.Any(p => p.UserId == userId) && c.Participants.Any(p => p.UserId == request.UserId));
            var chat = existing ?? new ConversationDto(Guid.NewGuid(), "Temporary", userId, [new ParticipantDto(userId, null), new ParticipantDto(request.UserId!, null)], Now, Now.AddDays(30), null, 0, 0);
            _chats[chat.Id] = chat;
            return Task.FromResult(new ConversationDetailDto(chat, []));
        }
    }

    public Task<ConversationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        lock (_gate)
        {
            var mine = _chats.Values.Where(c => c.Participants.Any(p => p.UserId == userId)).ToList();
            return Task.FromResult(new ConversationPageDto(mine, page ?? 1, pageSize ?? 20, mine.Count));
        }
    }

    public Task<ConversationDetailDto> GetAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(new ConversationDetailDto(Require(userId, conversationId), [], _events.GetValueOrDefault(conversationId) ?? []));
        }
    }

    public async Task<ConversationDetailDto> SendEventInviteAsync(string userId, SendEventInviteDto request, CancellationToken ct)
    {
        var started = await StartAsync(userId, new StartConversationDto(request.UserId), ct);
        lock (_gate)
        {
            var id = started.Conversation.Id;
            if (!_events.TryGetValue(id, out var events))
            {
                events = [];
                _events[id] = events;
            }

            events.Add(new ConversationEventDto(request.EventId, userId, Now));
            return new ConversationDetailDto(started.Conversation, [], [.. events]);
        }
    }

    public Task<IReadOnlyList<ClaimedKeyPackageDto>> ClaimKeyPackagesAsync(string userId, Guid conversationId, ClaimKeyPackagesDto request, CancellationToken ct)
    {
        Require(userId, conversationId);
        return Task.FromResult<IReadOnlyList<ClaimedKeyPackageDto>>([]);
    }

    public Task<SentChatMessageDto> SendAsync(string userId, Guid conversationId, SendChatMessageDto request, CancellationToken ct)
    {
        var chat = Require(userId, conversationId);
        if (request.Epoch != chat.Epoch)
        {
            throw new WineMatchException(ErrorCodes.ChatEpochConflict, "Wrong epoch.", StatusCodes.Status409Conflict);
        }

        lock (_gate)
        {
            if (!_messages.TryGetValue(conversationId, out var list))
            {
                list = [];
                _messages[conversationId] = list;
            }

            var message = new ChatMessageDto(list.Count + 1, request.Kind ?? "Application", userId, request.DeviceId, request.Epoch, request.Data ?? [], Now);
            list.Add(message);
            return Task.FromResult(new SentChatMessageDto(message.Seq, Now, chat));
        }
    }

    public Task<ChatMessageListDto> ListMessagesAsync(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct)
    {
        Require(userId, conversationId);
        lock (_gate)
        {
            var list = _messages.GetValueOrDefault(conversationId) ?? [];
            return Task.FromResult(new ChatMessageListDto(list.Where(m => m.Seq > (afterSeq ?? 0)).ToList(), false));
        }
    }

    public Task MarkReadAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        Require(userId, conversationId);
        return Task.CompletedTask;
    }

    private readonly Dictionary<string, ChatPreferencesDto> _preferences = new(StringComparer.Ordinal);

    public Task<ChatPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        lock (_gate)
        {
            return Task.FromResult(_preferences.GetValueOrDefault(userId) ?? new ChatPreferencesDto(true, true));
        }
    }

    public Task<ChatPreferencesDto> SavePreferencesAsync(string userId, SaveChatPreferencesDto request, CancellationToken ct)
    {
        var saved = new ChatPreferencesDto(request.ReadReceipts ?? true, request.TypingIndicators ?? true);
        lock (_gate)
        {
            _preferences[userId] = saved;
        }

        return Task.FromResult(saved);
    }

    public Task TypingAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        Require(userId, conversationId);
        return Task.CompletedTask;
    }

    public Task<ChatFileDto> RegisterFileAsync(string userId, Guid conversationId, RegisterChatFileDto request, CancellationToken ct)
    {
        Require(userId, conversationId);
        if (FailFileRegistration)
        {
            throw new WineMatchException(ErrorCodes.ServiceUnavailable, "Chat down.", StatusCodes.Status503ServiceUnavailable);
        }

        var file = new ChatFileDto(request.FileId, conversationId, request.StorageKey, request.Size);
        lock (_gate)
        {
            _files[file.FileId] = file;
        }

        return Task.FromResult(file);
    }

    public Task<ChatFileDto> GetFileAsync(string userId, Guid conversationId, Guid fileId, CancellationToken ct)
    {
        Require(userId, conversationId);
        lock (_gate)
        {
            if (_files.TryGetValue(fileId, out var file) && file.ConversationId == conversationId)
            {
                return Task.FromResult(file);
            }
        }

        throw new WineMatchException(ErrorCodes.ChatFileNotFound, "No file.", StatusCodes.Status404NotFound);
    }

    private ConversationDto Require(string userId, Guid conversationId)
    {
        lock (_gate)
        {
            if (_chats.TryGetValue(conversationId, out var chat) && chat.Participants.Any(p => p.UserId == userId))
            {
                return chat;
            }
        }

        throw new WineMatchException(ErrorCodes.ConversationNotFound, "No chat.", StatusCodes.Status404NotFound);
    }

    public List<string> DeletedUsers { get; } = [];

    /// <summary>What the service would export; by default an object naming the user.</summary>
    public JsonElement? Export { get; set; }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return Task.FromResult(Export ?? JsonSerializer.SerializeToElement(new Dictionary<string, string> { ["userId"] = userId }));
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        DeletedUsers.Add(userId);
        return Task.CompletedTask;
    }
}
