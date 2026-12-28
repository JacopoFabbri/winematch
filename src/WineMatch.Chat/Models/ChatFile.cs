namespace WineMatch.Chat.Models;

/// <summary>An encrypted file of a chat (a photo): the key to read it travels inside an MLS message.</summary>
public sealed record ChatFile
{
    public required Guid Id { get; init; }

    public required Guid ConversationId { get; init; }

    public required string UploaderId { get; init; }

    public required string StorageKey { get; init; }

    public required long Size { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static ChatFile Create(Guid conversationId, string uploaderId, RegisterFileRequest request, DateTimeOffset now)
    {
        return new() { Id = request.FileId, ConversationId = conversationId, UploaderId = uploaderId, StorageKey = request.StorageKey ?? string.Empty, Size = request.Size, CreatedAt = now };
    }

    public FileView ToView()
    {
        return new FileView(Id, ConversationId, StorageKey, Size);
    }
}
