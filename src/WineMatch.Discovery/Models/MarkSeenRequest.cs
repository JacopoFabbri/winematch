namespace WineMatch.Discovery.Models;

public sealed record MarkSeenRequest(IReadOnlyList<string> UserIds)
{
    public const int MaxUserIds = 50;
}
