namespace WineMatch.Api.Models.Chat;

public sealed record ChatDeviceDto(Guid DeviceId, string UserId, byte[] SignaturePublicKey, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt);
