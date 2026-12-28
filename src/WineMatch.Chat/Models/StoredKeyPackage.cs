namespace WineMatch.Chat.Models;

/// <summary>
/// An MLS key package of a device, opaque to the server. It is used once (claimed and deleted) to add the device to
/// a group; the last-resort package is reused when the others are over, so a device can always be added.
/// </summary>
public sealed record StoredKeyPackage
{
    public required Guid Id { get; init; }

    public required Guid DeviceId { get; init; }

    public required string UserId { get; init; }

    public required byte[] Data { get; init; }

    public required bool IsLastResort { get; init; }

    public required DateTimeOffset CreatedAt { get; init; }

    public static StoredKeyPackage Create(Device device, KeyPackageUpload upload, DateTimeOffset now)
    {
        return new() { Id = upload.Id, DeviceId = device.DeviceId, UserId = device.UserId, Data = upload.Data ?? [], IsLastResort = upload.IsLastResort, CreatedAt = now };
    }

    public ClaimedKeyPackage ToClaimed()
    {
        return new ClaimedKeyPackage(DeviceId, UserId, Id, Data);
    }
}
