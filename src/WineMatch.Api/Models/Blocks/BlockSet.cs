using WineMatch.Api.Models.Profiles;

namespace WineMatch.Api.Models.Blocks;

/// <summary>The users kept away from a user: the ones the user blocked and the ones who blocked the user.</summary>
public sealed class BlockSet
{
    public static readonly BlockSet Empty = new([]);

    private readonly HashSet<string> _userIds;

    private BlockSet(HashSet<string> userIds)
    {
        _userIds = userIds;
    }

    public static BlockSet From(BlockedIdsDto ids)
    {
        var userIds = new HashSet<string>(ids.Blocked, StringComparer.Ordinal);
        userIds.UnionWith(ids.BlockedBy);
        return new BlockSet(userIds);
    }

    public bool Contains(string userId)
    {
        return _userIds.Contains(userId);
    }
}
