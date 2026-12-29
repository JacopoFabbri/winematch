using System.Text.Json;
using WineMatch.Api.Models.Chat;

namespace WineMatch.Api.Clients.INT;

/// <summary>The Chat service (MLS delivery service). Errors arrive as <c>WineMatchException</c> with the service's code.</summary>
public interface IChatClient
{
    /// <summary>Throws <c>VALIDATION_FAILED</c>, <c>DEVICE_LIMIT_REACHED</c>.</summary>
    Task<ChatDeviceDto> RegisterDeviceAsync(string userId, RegisterChatDeviceDto request, CancellationToken ct);

    Task<IReadOnlyList<ChatDeviceDto>> ListDevicesAsync(string userId, CancellationToken ct);

    Task RemoveDeviceAsync(string userId, Guid deviceId, CancellationToken ct);

    /// <summary>Throws <c>DEVICE_NOT_FOUND</c>, <c>VALIDATION_FAILED</c>.</summary>
    Task<KeyPackageCountDto> UploadKeyPackagesAsync(string userId, Guid deviceId, UploadKeyPackagesDto request, CancellationToken ct);

    Task<KeyPackageCountDto> CountKeyPackagesAsync(string userId, Guid deviceId, CancellationToken ct);

    Task<IReadOnlyList<ChatWelcomeDto>> ListWelcomesAsync(string userId, Guid deviceId, CancellationToken ct);

    Task AcknowledgeWelcomeAsync(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct);

    /// <summary>Throws <c>CHAT_SELF</c>, <c>PROFILE_NOT_FOUND</c>.</summary>
    /// <summary>Starts the chat if needed and puts the event in it. Throws PROFILE_NOT_FOUND and CHAT_SELF.</summary>
    Task<ConversationDetailDto> SendEventInviteAsync(string userId, SendEventInviteDto request, CancellationToken ct);

    Task<ConversationDetailDto> StartAsync(string userId, StartConversationDto request, CancellationToken ct);

    Task<ConversationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct);

    /// <summary>Throws <c>CONVERSATION_NOT_FOUND</c> (also for a chat of others).</summary>
    Task<ConversationDetailDto> GetAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<IReadOnlyList<ClaimedKeyPackageDto>> ClaimKeyPackagesAsync(string userId, Guid conversationId, ClaimKeyPackagesDto request, CancellationToken ct);

    /// <summary>Throws <c>CHAT_EPOCH_CONFLICT</c> (409) when another commit came first.</summary>
    Task<SentChatMessageDto> SendAsync(string userId, Guid conversationId, SendChatMessageDto request, CancellationToken ct);

    Task<ChatMessageListDto> ListMessagesAsync(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct);

    Task MarkReadAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<ChatPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task<ChatPreferencesDto> SavePreferencesAsync(string userId, SaveChatPreferencesDto request, CancellationToken ct);

    Task TypingAsync(string userId, Guid conversationId, CancellationToken ct);

    Task<ChatFileDto> RegisterFileAsync(string userId, Guid conversationId, RegisterChatFileDto request, CancellationToken ct);

    /// <summary>Throws <c>CHAT_FILE_NOT_FOUND</c>.</summary>
    Task<ChatFileDto> GetFileAsync(string userId, Guid conversationId, Guid fileId, CancellationToken ct);

    /// <summary>Opens, renames, closes or fills the group chat of an event; idempotent.</summary>
    Task<EventChatDto> SyncEventChatAsync(Guid eventId, SyncEventChatDto request, CancellationToken ct);

    Task DeleteEventChatAsync(Guid eventId, CancellationToken ct);

    /// <summary>Deletes every datum of the user (idempotent): the account deletion of the gateway.</summary>
    Task DeleteUserDataAsync(string userId, CancellationToken ct);

    /// <summary>Everything the service keeps about the user, as it writes it (for the user's download).</summary>
    Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct);
}
