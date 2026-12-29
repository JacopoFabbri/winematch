using WineMatch.Profiles.Models;
using WineMatch.Profiles.Repositories.INT;
using WineMatch.Profiles.SubServices.INT;

namespace WineMatch.Profiles.SubServices.IMPL;

public sealed class ProfileSearchSubService : IProfileSearchSubService
{
    /// <summary>No paging on purpose: the search finds a person already known, it is not a directory of the users.</summary>
    internal const int MaxResults = 20;

    private readonly IProfileRepository _profiles;
    private readonly IBlockRepository _blocks;

    public ProfileSearchSubService(IProfileRepository profiles, IBlockRepository blocks)
    {
        _profiles = profiles;
        _blocks = blocks;
    }

    public async Task<IReadOnlyList<ProfileMatch>> SearchAsync(string viewerId, string? text, CancellationToken ct)
    {
        var name = text?.Trim() ?? string.Empty;
        if (name.Length is < Profile.DisplayNameMinLength or > Profile.DisplayNameMaxLength)
        {
            return [];
        }

        var excluded = new List<string> { viewerId };
        excluded.AddRange(await _blocks.ListBlockedIdsAsync(viewerId, ct));
        excluded.AddRange(await _blocks.ListBlockerIdsAsync(viewerId, ct));
        var found = await _profiles.SearchByNameAsync(name, excluded, MaxResults, ct);
        return found.Select(ProfileMatch.From).ToList();
    }
}
