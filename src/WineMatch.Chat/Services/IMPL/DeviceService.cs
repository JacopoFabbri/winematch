using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.Services.IMPL;

public sealed class DeviceService : IDeviceService
{
    private readonly IDeviceSubService _devices;
    private readonly IMessageSubService _messages;
    private readonly TimeProvider _time;

    public DeviceService(IDeviceSubService devices, IMessageSubService messages, TimeProvider time)
    {
        _devices = devices;
        _messages = messages;
        _time = time;
    }

    public async Task<DeviceView> RegisterAsync(string userId, RegisterDeviceRequest request, CancellationToken ct)
    {
        var device = await _devices.RegisterAsync(userId, request, _time.GetUtcNow(), ct);
        return device.ToView();
    }

    public Task<IReadOnlyList<DeviceView>> ListAsync(string userId, CancellationToken ct)
    {
        return _devices.ListAsync([userId], ct);
    }

    public Task RemoveAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        return _devices.RemoveAsync(userId, deviceId, ct);
    }

    public async Task<KeyPackageCount> UploadKeyPackagesAsync(string userId, Guid deviceId, UploadKeyPackagesRequest request, CancellationToken ct)
    {
        var now = _time.GetUtcNow();
        var device = await _devices.RequireAsync(userId, deviceId, now, ct);
        return await _devices.UploadKeyPackagesAsync(device, request, now, ct);
    }

    public async Task<KeyPackageCount> CountKeyPackagesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        var device = await _devices.RequireAsync(userId, deviceId, _time.GetUtcNow(), ct);
        return await _devices.CountKeyPackagesAsync(device.DeviceId, ct);
    }

    public async Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(string userId, Guid deviceId, CancellationToken ct)
    {
        var device = await _devices.RequireAsync(userId, deviceId, _time.GetUtcNow(), ct);
        return await _messages.ListWelcomesAsync(device.DeviceId, ct);
    }

    public async Task AcknowledgeWelcomeAsync(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        var device = await _devices.RequireAsync(userId, deviceId, _time.GetUtcNow(), ct);
        await _messages.DeleteWelcomeAsync(device.DeviceId, welcomeId, ct);
    }
}
