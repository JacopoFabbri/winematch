namespace WineMatch.Api.Models.V1;

public sealed record ChatDeviceResult(Guid DeviceId, string UserId, byte[] SignaturePublicKey, DateTimeOffset CreatedAt, DateTimeOffset LastSeenAt);
