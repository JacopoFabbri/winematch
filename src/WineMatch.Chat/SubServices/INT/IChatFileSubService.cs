using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

public interface IChatFileSubService
{
    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task<FileView> RegisterAsync(Guid conversationId, string uploaderId, RegisterFileRequest request, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>CHAT_FILE_NOT_FOUND</c> (404).</summary>
    Task<FileView> GetAsync(Guid conversationId, Guid fileId, CancellationToken ct);
}
