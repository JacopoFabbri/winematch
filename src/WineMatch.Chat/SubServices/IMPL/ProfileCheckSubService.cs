using WineMatch.Chat.Clients.INT;
using WineMatch.Chat.SubServices.INT;

namespace WineMatch.Chat.SubServices.IMPL;

public sealed class ProfileCheckSubService : IProfileCheckSubService
{
    private readonly IProfilesClient _profiles;

    public ProfileCheckSubService(IProfilesClient profiles)
    {
        _profiles = profiles;
    }

    public async Task RequireProfileAsync(string userId, CancellationToken ct)
    {
        await _profiles.GetAsync(userId, ct);
    }
}
