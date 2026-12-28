using WineMatch.Chat.Models;

namespace WineMatch.Chat.Services.INT;

public interface IDeviceService
{
    Task<DeviceView> RegisterAsync(string userId, RegisterDeviceRequest request, CancellationToken ct);

    Task<IReadOnlyList<DeviceView>> ListAsync(string userId, CancellationToken ct);

    Task RemoveAsync(string userId, Guid deviceId, CancellationToken ct);

    Task<KeyPackageCount> UploadKeyPackagesAsync(string userId, Guid deviceId, UploadKeyPackagesRequest request, CancellationToken ct);

    Task<KeyPackageCount> CountKeyPackagesAsync(string userId, Guid deviceId, CancellationToken ct);

    Task<IReadOnlyList<WelcomeView>> ListWelcomesAsync(string userId, Guid deviceId, CancellationToken ct);

    Task AcknowledgeWelcomeAsync(string userId, Guid deviceId, Guid welcomeId, CancellationToken ct);
}
