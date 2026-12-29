using WineMatch.Social.Clients.INT;
using WineMatch.Social.SubServices.INT;

namespace WineMatch.Social.SubServices.IMPL;

public sealed class BlockedUsersSubService : IBlockedUsersSubService
{
    private readonly IProfilesClient _profiles;

    public BlockedUsersSubService(IProfilesClient profiles)
    {
        _profiles = profiles;
    }

    public async Task<IReadOnlyList<string>> ListAsync(string viewerId, CancellationToken ct)
    {
        return (await _profiles.GetBlockedAsync(viewerId, ct)).All();
    }
}
