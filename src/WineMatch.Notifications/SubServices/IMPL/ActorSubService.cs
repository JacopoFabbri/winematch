using WineMatch.Notifications.Clients.INT;
using WineMatch.Notifications.SubServices.INT;

namespace WineMatch.Notifications.SubServices.IMPL;

public sealed partial class ActorSubService : IActorSubService
{
    private readonly IProfilesClient _profiles;
    private readonly ILogger<ActorSubService> _logger;

    public ActorSubService(IProfilesClient profiles, ILogger<ActorSubService> logger)
    {
        _profiles = profiles;
        _logger = logger;
    }

    public async Task<string?> DisplayNameAsync(string userId, CancellationToken ct)
    {
        // Nobody to name: WineMatch itself speaks.
        if (userId.Length == 0)
        {
            return null;
        }

        try
        {
            var profile = await _profiles.GetAsync(userId, ct);
            return profile.DisplayName;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The email or push still goes, with "someone" instead of the name.
            LogNameUnavailable(ex);
            return null;
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Actor name unavailable for a notification")]
    private partial void LogNameUnavailable(Exception exception);
}
