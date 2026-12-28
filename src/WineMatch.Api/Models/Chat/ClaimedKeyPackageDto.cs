namespace WineMatch.Api.Models.Chat;

public sealed record ClaimedKeyPackageDto(Guid DeviceId, string UserId, Guid KeyPackageId, byte[] Data);
