using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;
using WineMatch.ServiceDefaults.Contracts;
using WineMatch.ServiceDefaults.Messaging.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed partial class ProfileChangeSubService : IProfileChangeSubService
{
    private readonly IProfileRepository _profiles;
    private readonly IMessagePublisher _publisher;
    private readonly ILogger<ProfileChangeSubService> _logger;

    public ProfileChangeSubService(IProfileRepository profiles, IMessagePublisher publisher, ILogger<ProfileChangeSubService> logger)
    {
        _profiles = profiles;
        _publisher = publisher;
        _logger = logger;
    }

    public async Task TouchAsync(string userId, DateTimeOffset now, CancellationToken ct)
    {
        if (await _profiles.TouchAsync(userId, now, ct))
        {
            await PublishAsync(userId, now, ct);
        }
    }

    public async Task PublishAsync(string userId, DateTimeOffset now, CancellationToken ct)
    {
        try
        {
            await _publisher.PublishAsync(new ProfileChanged(userId, now), userId, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // The change is saved: the next sync of Discovery reads it from the cursor.
            LogPublishFailed(ex, userId);
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "ProfileChanged for {UserId} not published; Discovery will read it at the next sync")]
    private partial void LogPublishFailed(Exception exception, string userId);
}
