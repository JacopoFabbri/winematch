namespace WineMatch.Api.Models.Chat;

public static class ChatFileLimits
{
    /// <summary>A photo is resized in the browser before it is encrypted: a few hundred KB, far below this.</summary>
    public const long MaxBytes = 8 * 1024 * 1024;

    public const string ContentType = "application/octet-stream";

    /// <summary>The key never comes from the client: area, chat, a new id per file.</summary>
    public static string StorageKeyOf(Guid conversationId, Guid fileId)
    {
        return $"chat/{conversationId:N}/{fileId:N}.bin";
    }
}
