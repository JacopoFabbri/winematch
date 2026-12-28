using WineMatch.Chat.Models;

namespace WineMatch.Chat.SubServices.INT;

public interface IDeviceSubService
{
    /// <summary>Throws <c>VALIDATION_FAILED</c> and <c>DEVICE_LIMIT_REACHED</c> (409).</summary>
    Task<Device> RegisterAsync(string userId, RegisterDeviceRequest request, DateTimeOffset now, CancellationToken ct);

    Task<IReadOnlyList<DeviceView>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct);

    /// <summary>The user's device, marked as seen now. Throws <c>DEVICE_NOT_FOUND</c> (404).</summary>
    Task<Device> RequireAsync(string userId, Guid deviceId, DateTimeOffset now, CancellationToken ct);

    /// <summary>Throws <c>DEVICE_NOT_FOUND</c> (404).</summary>
    Task RemoveAsync(string userId, Guid deviceId, CancellationToken ct);

    /// <summary>Throws <c>VALIDATION_FAILED</c>.</summary>
    Task<KeyPackageCount> UploadKeyPackagesAsync(Device device, UploadKeyPackagesRequest request, DateTimeOffset now, CancellationToken ct);

    Task<KeyPackageCount> CountKeyPackagesAsync(Guid deviceId, CancellationToken ct);

    /// <summary>One package for each requested device among <paramref name="allowedUserIds"/>; devices without packages are left out.</summary>
    Task<IReadOnlyList<ClaimedKeyPackage>> ClaimAsync(IReadOnlyCollection<string> allowedUserIds, ClaimKeyPackagesRequest request, CancellationToken ct);

    Task<(int Devices, int KeyPackages)> DeleteUserAsync(string userId, CancellationToken ct);
}
