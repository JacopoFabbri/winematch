using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using WineMatch.Chat.Models;
using WineMatch.Chat.Options;
using WineMatch.Chat.Repositories.INT;
using WineMatch.Chat.SubServices.INT;
using WineMatch.ServiceDefaults.Errors;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class DeviceSubService : IDeviceSubService
{
    private readonly IDeviceRepository _devices;
    private readonly IKeyPackageRepository _keyPackages;
    private readonly IOptions<ChatOptions> _options;

    public DeviceSubService(IDeviceRepository devices, IKeyPackageRepository keyPackages, IOptions<ChatOptions> options)
    {
        _devices = devices;
        _keyPackages = keyPackages;
        _options = options;
    }

    public async Task<Device> RegisterAsync(string userId, RegisterDeviceRequest request, DateTimeOffset now, CancellationToken ct)
    {
        if (request.SignaturePublicKey is not { Length: > 0 and <= ChatLimits.SignatureKeyMaxBytes } key)
        {
            throw Invalid("signaturePublicKey", FieldErrorCodes.InvalidFormat, "The device has no valid signature public key.");
        }

        if (await _devices.CountAsync(userId, ct) >= _options.Value.MaxDevicesPerUser)
        {
            throw new WineMatchException(ErrorCodes.DeviceLimitReached, $"User {userId} has too many chat devices.", StatusCodes.Status409Conflict);
        }

        var device = Device.Create(userId, key, now);
        await _devices.AddAsync(device, ct);
        return device;
    }

    public async Task<IReadOnlyList<DeviceView>> ListAsync(IReadOnlyCollection<string> userIds, CancellationToken ct)
    {
        var devices = await _devices.ListAsync(userIds, ct);
        return devices.Select(ToView).ToList();
    }

    public async Task<Device> RequireAsync(string userId, Guid deviceId, DateTimeOffset now, CancellationToken ct)
    {
        var device = await _devices.FindAsync(deviceId, ct);
        if (device is null || !string.Equals(device.UserId, userId, StringComparison.Ordinal))
        {
            throw NotFound(deviceId);
        }

        await _devices.TouchAsync(deviceId, now, ct);
        return device;
    }

    public async Task RemoveAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        if (!await _devices.DeleteAsync(userId, deviceId, ct))
        {
            throw NotFound(deviceId);
        }
    }

    public async Task<KeyPackageCount> UploadKeyPackagesAsync(Device device, UploadKeyPackagesRequest request, DateTimeOffset now, CancellationToken ct)
    {
        var uploads = request.KeyPackages ?? [];
        if (uploads.Count is 0 or > ChatLimits.MaxKeyPackagesPerUpload)
        {
            throw Invalid("keyPackages", FieldErrorCodes.OutOfRange, "Wrong number of key packages.");
        }

        var packages = new List<StoredKeyPackage>();
        foreach (var upload in uploads)
        {
            if (upload.Id == Guid.Empty || upload.Data is not { Length: > 0 and <= ChatLimits.KeyPackageMaxBytes })
            {
                throw Invalid("keyPackages", FieldErrorCodes.InvalidFormat, "A key package is empty, too large or has no id.");
            }

            packages.Add(StoredKeyPackage.Create(device, upload, now));
        }

        var current = await _keyPackages.CountAsync(device.DeviceId, ct);
        if (current.Available + packages.Count(IsSingleUse) > _options.Value.MaxKeyPackagesPerDevice)
        {
            throw Invalid("keyPackages", FieldErrorCodes.OutOfRange, "Too many key packages for the device.");
        }

        await _keyPackages.AddAsync(packages, ct);
        return await _keyPackages.CountAsync(device.DeviceId, ct);
    }

    public Task<KeyPackageCount> CountKeyPackagesAsync(Guid deviceId, CancellationToken ct)
    {
        return _keyPackages.CountAsync(deviceId, ct);
    }

    public async Task<IReadOnlyList<ClaimedKeyPackage>> ClaimAsync(IReadOnlyCollection<string> allowedUserIds, ClaimKeyPackagesRequest request, CancellationToken ct)
    {
        var requested = request.DeviceIds ?? [];
        if (requested.Count is 0 or > ChatLimits.MaxClaimDevices)
        {
            throw Invalid("deviceIds", FieldErrorCodes.OutOfRange, "Wrong number of devices to claim.");
        }

        var allowed = await _devices.ListAsync(allowedUserIds, ct);
        var claimed = new List<ClaimedKeyPackage>();
        foreach (var deviceId in requested.Distinct())
        {
            if (!allowed.Any(d => d.DeviceId == deviceId))
            {
                continue;
            }

            var package = await _keyPackages.ClaimAsync(deviceId, ct);
            if (package is not null)
            {
                claimed.Add(package.ToClaimed());
            }
        }

        return claimed;
    }

    public async Task<(int Devices, int KeyPackages)> DeleteUserAsync(string userId, CancellationToken ct)
    {
        var keyPackages = await _keyPackages.DeleteUserAsync(userId, ct);
        var devices = await _devices.DeleteUserAsync(userId, ct);
        return (devices, keyPackages);
    }

    private static bool IsSingleUse(StoredKeyPackage package)
    {
        return !package.IsLastResort;
    }

    private static DeviceView ToView(Device device)
    {
        return device.ToView();
    }

    private static WineMatchException NotFound(Guid deviceId)
    {
        return new WineMatchException(ErrorCodes.DeviceNotFound, $"Chat device {deviceId} not found.", StatusCodes.Status404NotFound);
    }

    private static WineMatchException Invalid(string key, string code, string message)
    {
        return new WineMatchException(
            ErrorCodes.ValidationFailed,
            message,
            extensions: new Dictionary<string, object?> { [ProblemDetailsExtensionKeys.Problems] = new[] { FieldProblem.Create(key, code) } });
    }
}
