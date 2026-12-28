using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

public interface IMessageSubService
{
    /// <summary>
    /// Checks the request against the chat: kind, size, epoch (an application message must be for the current
    /// epoch), and that every welcome goes to a device of a participant. Throws <c>VALIDATION_FAILED</c> and
    /// <c>CHAT_EPOCH_CONFLICT</c> (409).
    /// </summary>
    ValidatedSend Validate(SendMessageRequest request, Conversation conversation, IReadOnlyList<DeviceView> participantDevices);

    Task<bool> HasApplicationMessageAsync(Guid conversationId, CancellationToken ct);

    /// <summary>Stores the message; a commit also moves the chat to the next epoch, or throws <c>CHAT_EPOCH_CONFLICT</c> (409).</summary>
    Task<long> StoreAsync(Guid conversationId, Device sender, ValidatedSend send, DateTimeOffset now, CancellationToken ct);

    Task<MessageList> ListAsync(Guid conversationId, long? afterSeq, int? limit, CancellationToken ct);

    Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(Guid deviceId, CancellationToken ct);

    Task DeleteWelcomeAsync(Guid deviceId, Guid welcomeId, CancellationToken ct);
}
