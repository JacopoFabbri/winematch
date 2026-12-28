namespace WineMatch.Chat.Models;

/// <summary>Sent by the gateway after it wrote the encrypted bytes to the storage.</summary>
public sealed record RegisterFileRequest(Guid FileId, string? StorageKey, long Size);
