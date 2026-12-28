namespace WineMatch.Chat.Models;

public sealed record ClaimedKeyPackage(Guid DeviceId, string UserId, Guid KeyPackageId, byte[] Data);
