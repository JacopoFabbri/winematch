using System.Text.Json;
using System.Globalization;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Models.Chat;
using WineMatch.ServiceDefaults.Clients;

namespace WineMatch.Api.Clients.IMPL;

public sealed class ChatClient : DownstreamClient, IChatClient
{
    private const string Base = "internal/chat/users/";

    public ChatClient(HttpClient http) : base(http)
    {
    }

    public Task<ChatDeviceDto> RegisterDeviceAsync(string userId, RegisterChatDeviceDto request, CancellationToken ct)
    {
        return PostAsync<RegisterChatDeviceDto, ChatDeviceDto>(Devices(userId), request, ct);
    }

    public Task<IReadOnlyList<ChatDeviceDto>> ListDevicesAsync(string userId, CancellationToken ct)
    {
        return GetAsync<IReadOnlyList<ChatDeviceDto>>(Devices(userId), ct);
    }

    public Task RemoveDeviceAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return DeleteAsync(Device(userId, deviceId), ct);
    }

    public Task<KeyPackageCountDto> UploadKeyPackagesAsync(string userId, Guid deviceId, UploadKeyPackagesDto request, CancellationToken ct)
    {
        return PostAsync<UploadKeyPackagesDto, KeyPackageCountDto>(Device(userId, deviceId) + "/key-packages", request, ct);
    }

    public Task<KeyPackageCountDto> CountKeyPackagesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return GetAsync<KeyPackageCountDto>(Device(userId, deviceId) + "/key-packages", ct);
    }

    public Task<IReadOnlyList<ChatWelcomeDto>> ListWelcomesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return GetAsync<IReadOnlyList<ChatWelcomeDto>>(Device(userId, deviceId) + "/welcomes", ct);
    }

    public Task AcknowledgeWelcomeAsync(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        return DeleteAsync(Device(userId, deviceId) + "/welcomes/" + welcomeId, ct);
    }

    public Task<ConversationDetailDto> SendEventInviteAsync(string userId, SendEventInviteDto request, CancellationToken ct)
    {
        return PostAsync<SendEventInviteDto, ConversationDetailDto>(Conversations(userId) + "/event-invites", request, ct);
    }

    public Task<ConversationDetailDto> StartAsync(string userId, StartConversationDto request, CancellationToken ct)
    {
        return PostAsync<StartConversationDto, ConversationDetailDto>(Conversations(userId), request, ct);
    }

    public Task<ConversationPageDto> ListAsync(string userId, int? page, int? pageSize, CancellationToken ct)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"?page={page ?? 1}&pageSize={pageSize ?? 20}");
        return GetAsync<ConversationPageDto>(Conversations(userId) + query, ct);
    }

    public Task<ConversationDetailDto> GetAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        return GetAsync<ConversationDetailDto>(Conversation(userId, conversationId), ct);
    }

    public Task<IReadOnlyList<ClaimedKeyPackageDto>> ClaimKeyPackagesAsync(string userId, Guid conversationId, ClaimKeyPackagesDto request, CancellationToken ct)
    {
        return PostAsync<ClaimKeyPackagesDto, IReadOnlyList<ClaimedKeyPackageDto>>(Conversation(userId, conversationId) + "/key-packages/claim", request, ct);
    }

    public Task<SentChatMessageDto> SendAsync(string userId, Guid conversationId, SendChatMessageDto request, CancellationToken ct)
    {
        return PostAsync<SendChatMessageDto, SentChatMessageDto>(Conversation(userId, conversationId) + "/messages", request, ct);
    }

    public Task<ChatMessageListDto> ListMessagesAsync(string userId, Guid conversationId, long? afterSeq, int? limit, CancellationToken ct)
    {
        var query = string.Create(CultureInfo.InvariantCulture, $"?afterSeq={afterSeq ?? 0}");
        if (limit is { } l)
        {
            query += string.Create(CultureInfo.InvariantCulture, $"&limit={l}");
        }

        return GetAsync<ChatMessageListDto>(Conversation(userId, conversationId) + "/messages" + query, ct);
    }

    public Task MarkReadAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        return PostAsync<object?>(Conversation(userId, conversationId) + "/read", null, ct);
    }

    public Task<ChatPreferencesDto> GetPreferencesAsync(string userId, CancellationToken ct)
    {
        return GetAsync<ChatPreferencesDto>(Preferences(userId), ct);
    }

    public Task<ChatPreferencesDto> SavePreferencesAsync(string userId, SaveChatPreferencesDto request, CancellationToken ct)
    {
        return PutAsync<SaveChatPreferencesDto, ChatPreferencesDto>(Preferences(userId), request, ct);
    }

    public Task TypingAsync(string userId, Guid conversationId, CancellationToken ct)
    {
        return PostAsync<object?>(Conversation(userId, conversationId) + "/typing", null, ct);
    }

    public Task<ChatFileDto> RegisterFileAsync(string userId, Guid conversationId, RegisterChatFileDto request, CancellationToken ct)
    {
        return PostAsync<RegisterChatFileDto, ChatFileDto>(Conversation(userId, conversationId) + "/files", request, ct);
    }

    public Task<ChatFileDto> GetFileAsync(string userId, Guid conversationId, Guid fileId, CancellationToken ct)
    {
        return GetAsync<ChatFileDto>(Conversation(userId, conversationId) + "/files/" + fileId, ct);
    }

    public Task<JsonElement> ExportUserDataAsync(string userId, CancellationToken ct)
    {
        return GetAsync<JsonElement>("internal/chat/users/" + Uri.EscapeDataString(userId) + "/export", ct);
    }

    public Task DeleteUserDataAsync(string userId, CancellationToken ct)
    {
        return DeleteAsync(Base + Uri.EscapeDataString(userId) + "/data", ct);
    }

    public Task<EventChatDto> SyncEventChatAsync(Guid eventId, SyncEventChatDto request, CancellationToken ct)
    {
        return PutAsync<SyncEventChatDto, EventChatDto>(OfEvent(eventId), request, ct);
    }

    public Task DeleteEventChatAsync(Guid eventId, CancellationToken ct)
    {
        return DeleteAsync(OfEvent(eventId), ct);
    }

    private static string OfEvent(Guid eventId)
    {
        return "internal/chat/events/" + eventId.ToString("D") + "/conversation";
    }

    private static string Preferences(string userId)
    {
        return Base + Uri.EscapeDataString(userId) + "/preferences";
    }

    private static string Devices(string userId)
    {
        return Base + Uri.EscapeDataString(userId) + "/devices";
    }

    private static string Device(string userId, Guid deviceId)
    {
        return Devices(userId) + "/" + deviceId;
    }

    private static string Conversations(string userId)
    {
        return Base + Uri.EscapeDataString(userId) + "/conversations";
    }

    private static string Conversation(string userId, Guid conversationId)
    {
        return Conversations(userId) + "/" + conversationId;
    }
}
