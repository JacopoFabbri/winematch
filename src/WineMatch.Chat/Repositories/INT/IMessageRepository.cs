using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IMessageRepository
{
    /// <summary>
    /// Stores the message and returns its sequence number. A commit moves the chat from the message epoch to the
    /// next one in the same transaction, with the welcomes of the devices it adds; null when the chat is no longer
    /// at that epoch (another commit won).
    /// </summary>
    Task<long?> AddAsync(MlsMessage message, IReadOnlyList<WelcomeUpload> welcomes, DateTimeOffset now, CancellationToken ct);

    Task<bool> HasApplicationMessageAsync(Guid conversationId, CancellationToken ct);

    Task<bool> HasApplicationMessageFromAsync(Guid conversationId, string userId, CancellationToken ct);

    Task<MessageList> ListAsync(Guid conversationId, long afterSeq, int limit, CancellationToken ct);

    Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(Guid deviceId, CancellationToken ct);

    Task DeleteWelcomeAsync(Guid deviceId, Guid welcomeId, CancellationToken ct);
}
