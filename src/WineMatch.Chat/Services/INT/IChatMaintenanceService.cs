using WineMatch.Chat.Models;

namespace WineMatch.Chat.Services.INT;

public interface IChatMaintenanceService
{
    /// <summary>Deletes the temporary chats past their time; returns how many.</summary>
    Task<int> DeleteExpiredAsync(CancellationToken ct);

    /// <summary>Devices, key packages and every chat of the user (the other participants lose it too). Idempotent.</summary>
    Task<UserDataDeletion> DeleteUserDataAsync(string userId, CancellationToken ct);
}
