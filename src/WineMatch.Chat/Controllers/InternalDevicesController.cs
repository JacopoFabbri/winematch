using Microsoft.AspNetCore.Mvc;
using WineMatch.Chat.Models;
using WineMatch.Chat.Services.INT;

namespace WineMatch.Chat.Controllers;

/// <summary>Chat devices of a user and their MLS key packages and welcomes. Called by the gateway only.</summary>
[ApiController]
[Route("internal/chat/users/{userId}/devices")]
[ApiExplorerSettings(GroupName = "Internal")]
public sealed class InternalDevicesController : ControllerBase
{
    private readonly IDeviceService _devices;

    public InternalDevicesController(IDeviceService devices)
    {
        _devices = devices;
    }

    [HttpPost]
    public Task<DeviceView> Register(string userId, RegisterDeviceRequest request, CancellationToken ct)
    {
        return _devices.RegisterAsync(userId, request, ct);
    }

    [HttpGet]
    public Task<IReadOnlyList<DeviceView>> List(string userId, CancellationToken ct)
    {
        return _devices.ListAsync(userId, ct);
    }

    [HttpDelete("{deviceId:guid}")]
    public async Task<NoContentResult> Remove(string userId, Guid deviceId, CancellationToken ct)
    {
        await _devices.RemoveAsync(userId, deviceId, ct);
        return NoContent();
    }

    [HttpPost("{deviceId:guid}/key-packages")]
    public Task<KeyPackageCount> UploadKeyPackages(string userId, Guid deviceId, UploadKeyPackagesRequest request, CancellationToken ct)
    {
        return _devices.UploadKeyPackagesAsync(userId, deviceId, request, ct);
    }

    [HttpGet("{deviceId:guid}/key-packages")]
    public Task<KeyPackageCount> CountKeyPackages(string userId, Guid deviceId, CancellationToken ct)
    {
        return _devices.CountKeyPackagesAsync(userId, deviceId, ct);
    }

    [HttpGet("{deviceId:guid}/welcomes")]
    public Task<IReadOnlyList<WelcomeView>> ListWelcomes(string userId, Guid deviceId, CancellationToken ct)
    {
        return _devices.ListWelcomesAsync(userId, deviceId, ct);
    }

    [HttpDelete("{deviceId:guid}/welcomes/{welcomeId:guid}")]
    public async Task<NoContentResult> AcknowledgeWelcome(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        await _devices.AcknowledgeWelcomeAsync(userId, deviceId, welcomeId, ct);
        return NoContent();
    }
}
