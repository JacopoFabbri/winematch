namespace WineMatch.Profiles.Models;

/// <summary>Who the user blocked and who blocked the user: the gateway keeps both away from the user.</summary>
public sealed record BlockedIds(IReadOnlyList<string> Blocked, IReadOnlyList<string> BlockedBy);
