namespace WineMatch.Social.Models;

/// <summary>Who the user blocked and who blocked the user: neither sees the comments and tags of the other.</summary>
public sealed record BlockedRef(IReadOnlyList<string> Blocked, IReadOnlyList<string> BlockedBy)
{
    public IReadOnlyList<string> All()
    {
        return Blocked.Concat(BlockedBy).Distinct(StringComparer.Ordinal).ToList();
    }
}
