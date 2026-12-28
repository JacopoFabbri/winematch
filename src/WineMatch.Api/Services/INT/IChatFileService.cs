using WineMatch.Api.Models.V1;
using WineMatch.Infra.Storage;

namespace WineMatch.Api.Services.INT;

/// <summary>Encrypted chat attachments: the bytes go to the gateway's storage, the Chat service keeps the reference.</summary>
public interface IChatFileService
{
    /// <summary>Throws <c>CONVERSATION_NOT_FOUND</c>, <c>CHAT_FILE_TOO_LARGE</c> (413), <c>STORAGE_UNAVAILABLE</c> (503).</summary>
    Task<ChatFileResult> UploadAsync(string userId, Guid chatId, Stream body, long? declaredLength, CancellationToken ct);

    /// <summary>Throws <c>CHAT_FILE_NOT_FOUND</c> (also for a file of another chat), <c>STORAGE_UNAVAILABLE</c>.</summary>
    Task<StoredFile> OpenAsync(string userId, Guid chatId, Guid fileId, CancellationToken ct);
}
