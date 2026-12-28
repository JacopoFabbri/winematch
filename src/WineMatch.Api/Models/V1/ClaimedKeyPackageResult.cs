namespace WineMatch.Api.Models.V1;

public sealed record ClaimedKeyPackageResult(Guid DeviceId, string UserId, Guid KeyPackageId, byte[] Data);
