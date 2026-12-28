using WineMatch.Chat.Models;

namespace WineMatch.Chat.Repositories.INT;

public interface IChatFileRepository
{
    /// <summary>Idempotent on the file id.</summary>
    Task AddAsync(ChatFile file, CancellationToken ct);

    Task<ChatFile?> FindAsync(Guid conversationId, Guid fileId, CancellationToken ct);

    Task<IReadOnlyList<string>> ListKeysAsync(Guid conversationId, CancellationToken ct);
}
