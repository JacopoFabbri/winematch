using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.Services.IMPL;

public sealed class ConversationService : IConversationService
{
    private readonly IConversationSubService _conversations;
    private readonly IDeviceSubService _devices;
    private readonly IMessageSubService _messages;
    private readonly IChatFileSubService _files;
    private readonly IChatEventsSubService _events;
    private readonly IProfileCheckSubService _profiles;
    private readonly IConversationEventSubService _attached;
    private readonly IChatPreferenceSubService _preferences;
    private readonly TimeProvider _time;

    public ConversationService(
        IConversationSubService conversations,
        IDeviceSubService devices,
        IMessageSubService messages,
        IChatFileSubService files,
        IChatEventsSubService events,
        IProfileCheckSubService profiles,
        IConversationEventSubService attached,
        IChatPreferenceSubService preferences,
        TimeProvider time)
    {
        _conversations = conversations;
        _devices = devices;
        _messages = messages;
        _files = files;
        _events = events;
        _profiles = profiles;
        _attached = attached;
        _preferences = preferences;
        _time = time;
    }

    public async Task<ConversationDetail> StartAsync(string userId, StartConversationRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(request.UserId) && !string.Equals(request.UserId, userId, StringComparison.Ordinal))
        {
            await _profiles.RequireProfileAsync(request.UserId, ct);
        }

        var (chat, expired) = await _conversations.StartDirectAsync(userId, request.UserId, now, ct);
        if (expired is not null)
        {
            await _events.RemovedAsync(expired, now, ct);
        }

        return await DetailAsync(userId, chat, ct);
    }

    public async Task<ConversationDetail> SendEventInviteAsync(string userId, SendEventInviteRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        if (!string.IsNullOrWhiteSpace(request.UserId) && !string.Equals(request.UserId, userId, StringComparison.Ordinal))
        {
            await _profiles.RequireProfileAsync(request.UserId, ct);
        }

        var (chat, expired) = await _conversations.StartDirectAsync(userId, request.UserId, now, ct);
        if (expired is not null)
        {
            await _events.RemovedAsync(expired, now, ct);
        }

        var conversationId = chat.Conversation.Id;
        var hadContent = await _messages.HasApplicationMessageAsync(conversationId, ct) || await _attached.AnyAsync(conversationId, ct);
        if (await _attached.AttachAsync(chat, userId, request.EventId, now, ct))
        {
            var isStarter = string.Equals(userId, chat.Conversation.StartedBy, StringComparison.Ordinal);
            await _events.TransitionAsync(chat, userId, new ApplicationTransition(isStarter && !hadContent, false), now, ct);
            await _events.MessageSentAsync(chat, 0, MessageKind.Application, userId, now, ct);
        }

        return await DetailAsync(userId, chat, ct);
    }

    public Task<ConversationPage> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        return _conversations.ListAsync(userId, PageRequest.Create(page, pageSize), _time.GetUtcNow(), ct);
    }

    public async Task<ConversationDetail> GetAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        var chat = await _conversations.RequireAsync(userId, conversationId, _time.GetUtcNow(), ct);
        return await DetailAsync(userId, chat, ct);
    }

    public async Task<IReadOnlyList<ClaimedKeyPackage>> ClaimKeyPackagesAsync(string userId, Guid conversationId, ClaimKeyPackagesRequest request, CancellationToken ct)
    {
        var chat = await _conversations.RequireAsync(userId, conversationId, _time.GetUtcNow(), ct);
        return await _devices.ClaimAsync(chat.ParticipantIds, request, ct);
    }

    public async Task<SentMessage> SendAsync(string userId, Guid conversationId, SendMessageRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var chat = await _conversations.RequireAsync(userId, conversationId, now, ct);
        var device = await _devices.RequireAsync(userId, request.DeviceId, now, ct);
        var participantDevices = await _devices.ListAsync(chat.ParticipantIds, ct);
        var send = _messages.Validate(request, chat.Conversation, participantDevices);

        // An event sent from the pool was already the starter's first content: no second ChatStarted.
        var hadApplicationMessage = send.Kind == MessageKind.Application
            && (await _messages.HasApplicationMessageAsync(conversationId, ct) || await _attached.AnyAsync(conversationId, ct));
        var seq = await _messages.StoreAsync(conversationId, device, send, now, ct);
        var transition = ApplicationTransition.None;
        if (send.Kind == MessageKind.Application)
        {
            transition = await _conversations.RecordApplicationAsync(chat.Conversation, userId, hadApplicationMessage, now, ct);
            await _conversations.MarkReadAsync(conversationId, userId, now, ct);
        }

        await _events.MessageSentAsync(chat, seq, send.Kind, userId, now, ct);
        await _events.TransitionAsync(chat, userId, transition, now, ct);
        return new SentMessage(seq, now, await _conversations.ViewAsync(userId, conversationId, ct));
    }

    public async Task<MessageList> ListMessagesAsync(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct)
    {
        await _conversations.RequireAsync(userId, conversationId, _time.GetUtcNow(), ct);
        return await _messages.ListAsync(conversationId, afterSeq, limit, ct);
    }

    public async Task MarkReadAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var chat = await _conversations.RequireAsync(userId, conversationId, now, ct);
        await _conversations.MarkReadAsync(conversationId, userId, now, ct);
        await _events.ReadAsync(chat, userId, await _preferences.ReadAudienceAsync(chat, userId, ct), now, ct);
    }

    public async Task TypingAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var chat = await _conversations.RequireAsync(userId, conversationId, now, ct);
        var audience = await _preferences.TypingAudienceAsync(chat, userId, ct);
        if (audience.Count > 0)
        {
            await _events.TypingAsync(chat, userId, audience, now, ct);
        }
    }

    public async Task<FileView> RegisterFileAsync(string userId, Guid conversationId, RegisterFileRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        await _conversations.RequireAsync(userId, conversationId, now, ct);
        return await _files.RegisterAsync(conversationId, userId, request, now, ct);
    }

    public async Task<FileView> GetFileAsync(string userId, Guid conversationId, Guid fileId, CancellationToken ct)
    {
        await _conversations.RequireAsync(userId, conversationId, _time.GetUtcNow(), ct);
        return await _files.GetAsync(conversationId, fileId, ct);
    }

    private async Task<ConversationDetail> DetailAsync(string userId, RequiredConversation chat, CancellationToken ct)
    {
        var view = await _conversations.ViewAsync(userId, chat.Conversation.Id, ct);
        var devices = await _devices.ListAsync(chat.ParticipantIds, ct);
        var attached = await _attached.ListAsync(chat.Conversation.Id, ct);
        return new ConversationDetail(view, devices, attached);
    }
}
