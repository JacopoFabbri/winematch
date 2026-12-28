namespace WineMatch.Chat.Models;

public sealed record DeviceView(Guid DeviceId, string UserId, byte[] SignaturePublicKey, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt);
