using WineMatch.Chat.Models;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed partial class ChatEventsSubService : IChatEventsSubService
{
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<ChatEventsSubService> _logger;

    public ChatEventsSubService(IMessagePublisher publisher, ILogger<ChatEventsSubService> logger)
    {
        _publisher = publisher;
        _logger = logger;
    }

    public Task MessageSentAsync(RequiredConversation chat, long seq, MessageKind kind, string senderId, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new ChatMessageSent(chat.Conversation.Id, seq, kind.ToString(), senderId, chat.ParticipantIds, now), chat.Conversation.Id, ct);
    }

    public async Task TransitionAsync(RequiredConversation chat, string senderId, ApplicationTransition transition, DateTimeOffset now, CancellationToken ct)
    {
        var conversation = chat.Conversation;
        if (transition.Started)
        {
            foreach (var recipient in chat.ParticipantIds)
            {
                if (!string.Equals(recipient, senderId, StringComparison.Ordinal))
                {
                    await PublishAsync(new ChatStarted(conversation.Id, senderId, recipient, now), conversation.Id, ct);
                }
            }
        }

        if (transition.BecamePermanent)
        {
            await PublishAsync(new ChatBecamePermanent(conversation.Id, conversation.StartedBy, senderId, chat.ParticipantIds, now), conversation.Id, ct);
        }
    }

    public Task ReadAsync(RequiredConversation chat, string readerId, IReadOnlyList<string> audience, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new ChatRead(chat.Conversation.Id, readerId, audience, now), chat.Conversation.Id, ct);
    }

    public Task TypingAsync(RequiredConversation chat, string userId, IReadOnlyList<string> audience, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new ChatTyping(chat.Conversation.Id, userId, audience, now), chat.Conversation.Id, ct);
    }

    public Task MembersChangedAsync(MembersChange change, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new ChatMembersChanged(change.ConversationId, change.AudienceIds, change.StorageKeys, now), change.ConversationId, ct);
    }

    public Task RemovedAsync(RemovedConversation removed, DateTimeOffset now, CancellationToken ct)
    {
        return PublishAsync(new ChatRemoved(removed.ConversationId, removed.ParticipantIds, removed.StorageKeys, now), removed.ConversationId, ct);
    }

    private async Task PublishAsync<T>(T message, Guid conversationId, CancellationToken ct)
        where T : class
    {
        try
        {
            await _publisher.PublishAsync(message, conversationId.ToString(), ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            LogPublishFailed(ex, typeof(T).Name);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Publishing {MessageType} failed; the devices will see the change at their next sync")]
    private partial void LogPublishFailed(Exception exception, string messageType);
}
