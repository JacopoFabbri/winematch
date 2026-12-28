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
    private readonly TimeProvider _time;

    public ConversationService(
        IConversationSubService conversations,
        IDeviceSubService devices,
        IMessageSubService messages,
        IChatFileSubService files,
        IChatEventsSubService events,
        IProfileCheckSubService profiles,
        TimeProvider time)
    {
        _conversations = conversations;
        _devices = devices;
        _messages = messages;
        _files = files;
        _events = events;
        _profiles = profiles;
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

        var hadApplicationMessage = send.Kind == MessageKind.Application && await _messages.HasApplicationMessageAsync(conversationId, ct);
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
        await _events.ReadAsync(chat, userId, now, ct);
    }

    public async Task TypingAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var chat = await _conversations.RequireAsync(userId, conversationId, now, ct);
        await _events.TypingAsync(chat, userId, now, ct);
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
        return new ConversationDetail(view, devices);
    }
}
