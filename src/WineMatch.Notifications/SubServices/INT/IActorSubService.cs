namespace WineMatch.Notifications.SubServices.INT;

public interface IActorSubService
{
    /// <summary>The display name of the user who caused the notification; null when Profiles has none or does not answer.</summary>
    Task<string?> DisplayNameAsync(string userId, CancellationToken ct);
}
