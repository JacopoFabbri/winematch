using WineMatch.Chat.Models;

namespace WineMatch.Chat.Services.INT;

public interface IConversationService
{
    /// <summary>Throws <c>CHAT_SELF</c>, <c>PROFILE_NOT_FOUND</c> (404).</summary>
    Task<ConversationDetail> StartAsync(string userId, StartConversationRequest request, CancellationToken ct);

    /// <summary>
    /// Starts the chat if needed (temporary, like a first message from the pool) and puts the event in it. The first
    /// content of the starter tells the other user (ChatStarted); the chat stays temporary until a written reply.
    /// </summary>
    Task<ConversationDetail> SendEventInviteAsync(string userId, SendEventInviteRequest request, CancellationToken ct);

    Task<ConversationPage> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>CONVERSATION_NOT_FOUND</c> (404).</summary>
    Task<ConversationDetail> GetAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<IReadOnlyList<ClaimedKeyPackage>> ClaimKeyPackagesAsync(string userId, Guid conversationId, ClaimKeyPackagesRequest request, CancellationToken ct);

    /// <summary>Throws <c>CONVERSATION_NOT_FOUND</c>, <c>DEVICE_NOT_FOUND</c> (404), <c>CHAT_EPOCH_CONFLICT</c> (409), <c>VALIDATION_FAILED</c>.</summary>
    Task<SentMessage> SendAsync(string userId, Guid conversationId, SendMessageRequest request, CancellationToken ct);

    Task<MessageList> ListMessagesAsync(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct);

    Task MarkReadAsync(string userId, Guid conversationId, CancellationToken ct);

    Task TypingAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<FileView> RegisterFileAsync(string userId, Guid conversationId, RegisterFileRequest request, CancellationToken ct);

    /// <summary>Throws <c>CONVERSATION_NOT_FOUND</c>, <c>CHAT_FILE_NOT_FOUND</c> (404).</summary>
    Task<FileView> GetFileAsync(string userId, Guid conversationId, Guid fileId, CancellationToken ct);
}
