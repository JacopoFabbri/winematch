using Microsoft.AspNetCore.Mvc;
using WineMatch.Api.Clients.INT;
using WineMatch.Api.Mappers.INT;
using WineMatch.Api.Models.V1;

namespace WineMatch.Api.Controllers;

/// <summary>
/// The caller's browsers as end-to-end chat devices: each has its own signature key and publishes MLS key packages,
/// which the others use to add it to a chat; the welcomes are the invitations into the chats.
/// </summary>
[ApiController]
[Route("api/v1/chat/devices")]
[ApiExplorerSettings(GroupName = ApiDocs.V1)]
public sealed class ChatDevicesController : V1ControllerBase
{
    private readonly IChatClient _chat;
    private readonly IChatV1Mapper _mapper;

    public ChatDevicesController(IChatClient chat, IChatV1Mapper mapper)
    {
        _chat = chat;
        _mapper = mapper;
    }

    [HttpPost]
    public async Task<ChatDeviceResult> Register(RegisterChatDeviceV1Request request, CancellationToken ct)
    {
        return _mapper.ToDevice(await _chat.RegisterDeviceAsync(CurrentUserId, _mapper.ToRegisterDevice(request), ct));
    }

    [HttpGet]
    public async Task<IReadOnlyList<ChatDeviceResult>> List(CancellationToken ct)
    {
        var devices = await _chat.ListDevicesAsync(CurrentUserId, ct);
        return devices.Select(_mapper.ToDevice).ToList();
    }

    [HttpDelete("{deviceId:guid}")]
    public async Task<IActionResult> Remove(Guid deviceId, CancellationToken ct)
    {
        await _chat.RemoveDeviceAsync(CurrentUserId, deviceId, ct);
        return NoContent();
    }

    [HttpPost("{deviceId:guid}/key-packages")]
    public async Task<KeyPackageCountResult> UploadKeyPackages(Guid deviceId, UploadKeyPackagesV1Request request, CancellationToken ct)
    {
        return _mapper.ToKeyPackageCount(await _chat.UploadKeyPackagesAsync(CurrentUserId, deviceId, _mapper.ToUploadKeyPackages(request), ct));
    }

    [HttpGet("{deviceId:guid}/key-packages")]
    public async Task<KeyPackageCountResult> CountKeyPackages(Guid deviceId, CancellationToken ct)
    {
        return _mapper.ToKeyPackageCount(await _chat.CountKeyPackagesAsync(CurrentUserId, deviceId, ct));
    }

    [HttpGet("{deviceId:guid}/welcomes")]
    public async Task<IReadOnlyList<ChatWelcomeResult>> ListWelcomes(Guid deviceId, CancellationToken ct)
    {
        var welcomes = await _chat.ListWelcomesAsync(CurrentUserId, deviceId, ct);
        return welcomes.Select(_mapper.ToWelcome).ToList();
    }

    [HttpDelete("{deviceId:guid}/welcomes/{welcomeId:guid}")]
    public async Task<IActionResult> AcknowledgeWelcome(Guid deviceId, Guid welcomeId, CancellationToken ct)
    {
        await _chat.AcknowledgeWelcomeAsync(CurrentUserId, deviceId, welcomeId, ct);
        return NoContent();
    }
}
